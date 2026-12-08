namespace ShGame.Net.Client.Services;

using ShGame.Net.Shared;
using ShGame.Net.Shared.Services;
using ShGame.Shared.Interfaces;
using ShGame.Types;
using ShGame.Util;

using System.Net;
using System.Threading.Tasks;

public class NetworkService : IDisposable {

	private readonly IClockService clockService;
	private readonly Logger logger = new(new LoggingLevel("NetHandler"));

	private bool stop = false;

	private readonly Socket socket;

	public bool Connected => socket.Connected;

	public NetworkService(IClockService clockService, Configuration config) {
		this.clockService = clockService;
		var address = IPAddress.Parse(config.Address);
		var port = config.Port;
		socket = new(address, port);
	}

	public void Dispose() {
		socket.Dispose();
	}

	public async Task<Map> GetMapAsync() {
		logger.Log("getting Map");
		await socket.SendPacketAsync(new Packet(PacketType.Map));
		Packet response = await socket.RecievePacketAsync();
		Map map = new();
		for (int i = 0; i<Constants.OBSTACLE_COUNT; i++) {
			int offset = i*Obstacle.SizeInBytesForNetwork;
			unsafe {
				map.Obstacles[i] = SerializerService.DeserializeObstacle(response.Payload, offset);
			}
		}
		response.Dispose();
		return map;
	}

	public async Task<double> GetTimeOffsetToServer() {
		Packet request = new Packet(PacketType.Time);
		unsafe {
			SerializerService.SerializeTime(request.Payload, clockService.GetLocalTime());
		}
		await socket.SendPacketAsync(request);
		Packet response = await socket.RecievePacketAsync();

		double sentTime;
		double serverTime;

		unsafe {
			sentTime = SerializerService.DeserializeTime(response.Payload);
			serverTime = SerializerService.DeserializeTime(response.Payload, sizeof(double));
		}

		response.Dispose();

		double localTime = clockService.GetLocalTime();
		double rtt = localTime - sentTime;
		return serverTime + rtt / 2 - localTime;
	}

	public async Task<Bullet[]> GetBulletsAsync() {
		//logger.Log("getting bullets");
		await socket.SendPacketAsync(new Packet(PacketType.Bullets));
		Packet response = await socket.RecievePacketAsync();
		Bullet[] bullets = new Bullet[Constants.BULLET_COUNT];
		for (int i = 0; i<Constants.BULLET_COUNT; i++) {
			int offset = i*Bullet.SizeInBytesForNetwork;
			unsafe {
				bullets[i] = SerializerService.DeserializeBullet(response.Payload, offset);
			}
		}
		response.Dispose();
		return bullets;
	}

	public async Task UpdatePlayerAsync(Player player) {
		Packet request = new Packet(PacketType.UpdatePlayer);
		unsafe {
			SerializerService.SerializePlayer(request.Payload, player);
		}
		await socket.SendPacketAsync(request);
	}

	public async Task<Player[]> GetPlayersAsync() {
		Packet request = new Packet(PacketType.GetPlayers);
		await socket.SendPacketAsync(request);
		Packet response = await socket.RecievePacketAsync();
		Player[] players = new Player[Constants.PLAYER_COUNT];
		for (int i = 0; i<Constants.PLAYER_COUNT; i++) {
			int offset = i*Player.SizeInBytesForNetwork;
			unsafe {
				players[i] = new();
				SerializerService.DeserializePlayer(response.Payload, players[i], offset);
			}
		}
		response.Dispose();
		return players;
	}

	public async Task<Player> RegisterToServerAsync() {
		await socket.SendPacketAsync(new Packet(PacketType.Register));
		Packet response = await socket.RecievePacketAsync();
		Player player = new();
		unsafe {
			SerializerService.DeserializePlayer(response.Payload, player);
		}
		response.Dispose();
		return player;
		
	}
}
