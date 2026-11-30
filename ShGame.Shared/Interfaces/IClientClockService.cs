namespace ShGame.Shared.Interfaces;

public interface IClientClockService : IClockService {


	public void SetRequestTransferMilli(long millis);
}
