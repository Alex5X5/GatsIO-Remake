namespace ShGame.Shared.Services;

//using ShGame.Game.GameObjects;
using ShGame.Math;
using ShGame.Util;
using ShGame.Types;
using ShGame.Shared.Interfaces;

using SimpleLogging.logging;

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

public class GameService {

	private bool Idle = true;
	private bool Run = false;

	private CancellationTokenSource InterruptSource;

	public ReaderWriterLockSlim PlayersAccessLock;
	public ReaderWriterLockSlim ObstaclesAccessLock;
	public ReaderWriterLockSlim BulletsAccessLock;	

	private readonly Logger logger;
	private readonly IClockService clockService;

	public Player[] Players;
	public Bullet[] Bullets;

	public Map Map = new();

	public GameService(IClockService clockService) {
		this.clockService = clockService;
		logger = new(new LoggingLevel("Game"));
		Players = new Player[Constants.PLAYER_COUNT];
		for (int i = 0; i<Constants.PLAYER_COUNT; i++)
			Players[i]=new();
		Bullets = new Bullet[Constants.BULLET_COUNT];
		for (int i = 0; i<Constants.BULLET_COUNT; i++)
			Bullets[i]=new();
		InterruptSource = new CancellationTokenSource();
		PlayersAccessLock = new ReaderWriterLockSlim();
		ObstaclesAccessLock = new ReaderWriterLockSlim();
		BulletsAccessLock = new ReaderWriterLockSlim();
	}

	public void StartAllLoops() {
		Run=true;
		StartNewLoop(PlayerMoveLoop);
		StartNewLoop(PlayerShootLoop);
		StartNewLoop(BulletMoveLoop);
	}

	public void Stop() {
		Run = false;
		InterruptSource.Cancel();
		Task.Delay(1000);
		InterruptSource.Dispose();
		PlayersAccessLock.Dispose();
		ObstaclesAccessLock.Dispose();
		BulletsAccessLock.Dispose();
	}

	#region game loops

	private delegate void RefAction<T>(ref T item);

	private void StartNewLoop(Action loop) {
		new Thread(
			() => {
				logger.Log("start loop");
				long nextExecution = DateTime.Now.Ticks + Constants.TARGET_LOOP_DELAY_TICKS;
				while (Run) {
					while (DateTime.Now.Ticks<nextExecution && Run)
						Thread.Sleep(Constants.LOOP_FRAGMENT_SLEEP_TIMESPAN);
					nextExecution = DateTime.Now.Ticks + Constants.TARGET_LOOP_DELAY_TICKS;
					loop();
				}
			}
		//,
		//InterruptSource.Token
		).Start();
	}

	private void ForEachPlayer(Action<Player> action) {
		if (Players.Length == 0)
			return;
		for (int i = 0; i<Constants.PLAYER_COUNT; i++) {
			action(Players[i]);
		}
	}

	private void ForEachBullet(RefAction<Bullet> action) {
		for (int i = 0; i<Constants.BULLET_COUNT; i++) {
			action(ref Bullets[i]);
		}
	}

	public void PlayerMoveLoop() {
		void MovePlayer(Player p) {
			if (p.Health >= 0)
				p.Move();
		}

		try {
			ForEachPlayer(MovePlayer);
		} catch (Exception e) {
			Console.WriteLine("An error occured while running moving players");
		}
	}

	public void PlayerShootLoop() {

		void PlayerShoot(Player p) {
			if (p.IsShooting == 0x1 && p.Weapon.CooldownTicksDone==0) {
				AllocBullet(p);
				p.Weapon.CooldownTicksDone = p.Weapon.CooldownTicks;
			}
			if (p.Weapon.CooldownTicksDone>0)
				p.Weapon.CooldownTicksDone--;
		}

		try {
			ForEachPlayer(PlayerShoot);
		} catch (Exception e) {
			Console.WriteLine("An error occured while running player shoot loop");
		}
	}

	public void BulletMoveLoop() {

		void MoveBullet(ref Bullet b) {
			if (b.Lifetime == -1)
				return;
			
			double age = clockService.GetServerTime() - b.SpawnTime;


			if (age < 0)
				age = 0;

			if (age > b.Lifetime) {
				DeallocBullet(ref b);
				return;
			}

			b.Pos = b.SpawnPos.Add(b.Dir.Scl(b.Speed * age * 0.05));

			Console.WriteLine($"age of bullet is {age}");
			Console.WriteLine($"speed of bullet is {b.Speed}");
			Console.WriteLine($"pos of bullet is {b.Pos}");
			Console.WriteLine("");

			if (b.CheckPlayerCollision(Players, out Player target)) {
				HitPlayer(ref GetPlayerById(target.PlayerUUID));
				DeallocBullet(ref b);
				return;
			}
				
			if (b.CheckObstacleCollision(Map.Obstacles)) {
				DeallocBullet(ref b);
				return;
			}
			
			if (b.Pos.X<0|b.Pos.Y<0|b.Pos.X>Constants.MAP_GRID_WIDTH|b.Pos.Y>Constants.MAP_GRID_HEIGHT)
				DeallocBullet(ref b);
		}

		try {
			ForEachBullet(MoveBullet);
		} catch (Exception e) {
			Console.WriteLine("An error occured while running bullet move loop");
		}

		Volatile.Write(ref lastBulletTick, Stopwatch.GetTimestamp());
	}

	private void HitPlayer(ref Player player) {
		GetPlayerById(player.PlayerUUID).Health -= 10;
		if (player.Health >= 0)
			return;
		RespawnPlayer(ref player);
	}

	private void RespawnPlayer(ref Player player) {
		player.Pos = new(300, 100, 0);
		player.Health = Player.MAX_HEALTH;
	}

	private long lastBulletTick = Stopwatch.GetTimestamp();
	public double GetBulletTickAlpha() {
		double elapsed = (Stopwatch.GetTimestamp() - Volatile.Read(ref lastBulletTick)) / (double)Stopwatch.Frequency;
		double tickLength = Constants.TARGET_LOOP_DELAY_TICKS / (double)TimeSpan.TicksPerSecond;
		return Math.Clamp(elapsed / tickLength, 0.0, 1.0);
	}

	public void MergeBulletSnapshot(Bullet[] snapshot, double latencyTicks) {
		for(int i=0; i<Constants.BULLET_COUNT; i++) {
			Bullets[i].SpawnPos = snapshot[i].SpawnPos;
			Bullets[i].SpawnTime = snapshot[i].SpawnTime;
			Bullets[i].Lifetime = snapshot[i].Lifetime;
		}
	}

	#endregion game loops

	#region obstacle generation

	public void SpreadObstacles() {
		logger.Log("generating Obstacles");
		int c = 0;
		//spreading obstacles over OBSTACKLE_ROWS rows
		for (int row = 0; row<Constants.OBSTACKLE_ROWS; row++)
			//spreading obstacles over OBSTACKLE_LINES lines so there are OBSTACKLE_ROWS*OBSTACKLE_LINES obstacles all together
			for (int line = 0; line<Constants.OBSTACKLE_LINES; line++) {
				PlaceObstacles(1 + row, 1 + line, c);
				//c is the position of the obstacle in the arary
				c++;
			}
	}

	public void PlaceObstacles(int row, int line, int offset) {
		//since there are OBSTACLE_ROWS rows the distance between the rows has to be MAP_WIDTH/OBSTACLE_ROWS
		row = Constants.MAP_GRID_WIDTH / Constants.OBSTACKLE_ROWS * row;
		//substract half of the distance between the rows so the obstakles get placed in the middle of each row
		row -= (int)(0.5 * Constants.MAP_GRID_WIDTH / Constants.OBSTACKLE_ROWS);
		//since there are OBSTACKLE_LINES lines the distance between the lines has to be MAP_HEIGHT/OBSTACKLE_LINES
		line = Constants.MAP_GRID_HEIGHT / Constants.OBSTACKLE_LINES * line;
		//substract half of the distance between the lines so the obstakles get placed in the middle of each line
		line -= (int)(0.5 * Constants.MAP_GRID_HEIGHT / Constants.OBSTACKLE_LINES);
		Random r = new();
		Map.Obstacles[offset] = new Obstacle(
			new Vector3d(
				//the obstacles may also be offset by half the distance to the next row/line
				//first add half of the distance between the rows to x
				//then substract a random number between 0 and OBSTACLE_ROW_DISANCE from it
				row + Constants.OBSTACLE_ROW_DISANCE / 2 - r.Next(0, Constants.OBSTACLE_ROW_DISANCE),
				//first add half of the distance between the lines to y
				//then substract a random number between 0 and OBSTACLE_LINE_DISTANCE from it
				line + Constants.OBSTACLE_LINE_DISTANCE /2 + r.Next(0, Constants.OBSTACLE_LINE_DISTANCE),
				0
			),
			//the upper bound of the type must be 4 becuase 3 ist the maxumum possible type but the upper bound is not included
			(byte)r.Next(1, 4)
		);
		logger.Log("generated new Obstacle ", new MessageParameter("obstacle", Map.Obstacles[offset]));
	}

	#endregion obstacle placement

	public ref Player GetPlayerById(short playerId) {
		for (int i = 0; i<Players.Length; i++)
			if (Players[i].PlayerUUID == playerId)
				return ref Players[i];
		throw new InvalidOperationException($"player with id {playerId} not found");
	}

	private void AllocBullet(Player p) {
		logger.Log("alloc bullet");
		for (int i = 0; i<Constants.BULLET_COUNT; i++) {
			if (Bullets[i].Lifetime==-1) {
				Bullets[i].Lifetime = p.Weapon.BulletLifetime;
				Bullets[i].SpawnTime = clockService.GetServerTime();
				Bullets[i].SpawnPos = new(p.Pos.Add(p.LookDir.Scl(Player.RADIUS)));
				Bullets[i].Pos = Bullets[i].SpawnPos;
				Bullets[i].Dir = p.LookDir;
				Bullets[i].Speed = p.Weapon.BulletSpeed;
				Bullets[i].OwnerHandle = p.PlayerUUID;
				return;
			}
		}
	}

	private void DeallocBullet(ref Bullet b) {
		logger.Log("dealloc bullet");
		b.Pos = new(10, 10, 0);
		b.Dir = new(0, 1, 0);
		b.Speed = 0;
		b.Lifetime = -1;
	}
}
