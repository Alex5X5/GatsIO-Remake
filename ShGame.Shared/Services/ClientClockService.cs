namespace ShGame.Shared.Services;

using ShGame.Shared.Interfaces;

using System;
using System.Diagnostics;

public class ClientClockService : IClientClockService {

	Stopwatch localClock = Stopwatch.StartNew();
	double LocalTime => localClock.Elapsed.TotalSeconds;
	double offset;                       // serverTime - localTime
	double bestRtt = double.MaxValue;


	public void SetRequestTransferMilli(long millis) {
		     
	}

	public long GetCurrentMilli() {
		return (long)localClock.Elapsed.TotalMilliseconds;
	}
}
