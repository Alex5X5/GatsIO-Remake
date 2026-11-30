namespace ShGame.Shared.Services;

using System.Diagnostics;

using ShGame.Shared.Interfaces;

public class ServerClockService : IClockService {

	private readonly Stopwatch serverClock = Stopwatch.StartNew();

	public double GetLocalTime() {
		return serverClock.Elapsed.TotalMilliseconds;
	}

	public double GetServerTime() {
		return GetLocalTime();
	}
}
