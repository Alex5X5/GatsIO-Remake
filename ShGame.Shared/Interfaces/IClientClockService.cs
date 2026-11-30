namespace ShGame.Shared.Interfaces;

public interface IClientClockService : IClockService {

	public void SetOffset(double millis);

}
