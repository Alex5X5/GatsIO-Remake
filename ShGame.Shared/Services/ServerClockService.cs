namespace ShGame.Shared.Services;

using System.Diagnostics;

using ShGame.Shared.Interfaces;

public class ServerClockService : IClockService {

	private readonly Stopwatch serverClock = Stopwatch.StartNew();

	public double GetCurrentMilli() {
		return serverClock.Elapsed.TotalMilliseconds;
	}
}
