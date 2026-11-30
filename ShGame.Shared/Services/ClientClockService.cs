namespace ShGame.Shared.Services;

using System.Diagnostics;

using ShGame.Shared.Interfaces;

public class ClientClockService : IClientClockService {

	private readonly Stopwatch localClock = Stopwatch.StartNew();
	double offset = 0;


	public void SetOffset(double millis) {
		offset = millis;
	}

	public double GetLocalTime() {
		return localClock.Elapsed.TotalMilliseconds;
	}

	public double GetServerTime() {
		return GetLocalTime() + offset;
	}
}
