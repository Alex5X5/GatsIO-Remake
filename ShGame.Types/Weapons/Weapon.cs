namespace ShGame.Types.Weapons;

using ShGame.Math;

public abstract class Weapon {

	public readonly WeaponIdentifier Identifier;

	public readonly short CooldownTicks;
	public readonly short BulletSpeed = 15;
	public readonly short BulletLifetime;
	public short CooldownTicksDone = 0;

	public Weapon(WeaponIdentifier identifier, short cooldownTicks, short lifetime) {
		Identifier = identifier;
		CooldownTicks = cooldownTicks;
		BulletLifetime = lifetime;
	}

	protected abstract Vector3d GetBulletSpawnPos(Vector3d pos, Vector3d dir);
}
