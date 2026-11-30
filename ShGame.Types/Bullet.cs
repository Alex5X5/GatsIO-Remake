namespace ShGame.Types;

using ShGame.Math;

public struct Bullet {

	public Vector3d Pos;
	public Vector3d Dir;
	public Vector3d SpawnPos;
	public double SpawnTime;

	private byte WIDTH, LENGHT;

	public short Speed;
	public short Lifetime;
	public short OwnerHandle;
	public const int SizeInBytesForNetwork = 46;

	public Bullet() : this(Vector3d.Zero, Vector3d.Zero, Vector3d.Zero, 0, -1, 0, 0) { }

	public Bullet(Vector3d pos, Vector3d dir, Vector3d spawn, double spawnTime, short lifetime, int _width, int _length) {
		Pos = pos;
		Dir = dir;
		SpawnPos = spawn;
		SpawnTime = spawnTime;
		WIDTH = (byte)(_width>0 ? _width : 5);
		LENGHT = (byte)(_length>0 ? _length : 5);
		Lifetime = lifetime;
	}

	public void Move() {
		Pos = Pos.Add(
			Dir.Scl(Speed)
		);
		//if (Pos.x<0|Pos.y<0|Pos.x>Constants.MAP_GRID_WIDTH|Pos.y>Constants.MAP_GRID_HEIGHT) {
		//	Dealloc();
		//}
		//dirty = true;
	}

	public bool CheckObstacleCollision(Obstacle[] obstacles) {
		bool collided = false;
		foreach (Obstacle obstacle in obstacles) {
			Vector3d bulletCorner1 = Pos;
			Vector3d bulletCorner2 = Pos.Cpy().Add(WIDTH, LENGHT, 0);

			Vector3d obstacleCorner1 = obstacle.Pos;
			Vector3d obstacleCorner2 = obstacle.Pos.Cpy().Add(obstacle.WIDTH, obstacle.HEIGHT, 0);


			if (
				bulletCorner1.X <= obstacleCorner2.X && bulletCorner1.Y <= obstacleCorner2.Y &&
				bulletCorner2.X >= obstacleCorner1.X && bulletCorner2.Y >= obstacleCorner1.Y
			) {
				collided = true;
			}
		}
		return collided;
	}

	public bool CheckPlayerCollision(Player[] players, out Player player) {
		bool collided = false;
		player = new();
		foreach (Player p in players) {
			if (OwnerHandle == p.PlayerUUID)
				continue;
			if (p.CenterPos.Dst(Pos) > Player.RADIUS)
				continue;
			player = p;	
			collided = true;
			break;
		}
		return collided;
	}


	public override string ToString() => "ShGame.Types.Bullet[Pos:"+Pos.ToString()+", Dir:"+Dir.ToString()+"]";
}