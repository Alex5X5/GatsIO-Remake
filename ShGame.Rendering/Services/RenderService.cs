namespace ShGame.Rendering.Services;

using ShGame.Drawing;
using ShGame.Shared.Services;
using ShGame.Math;
using ShGame.Types;
using ShGame.Util;

public class RenderService {

	private GameService game;
	private ShadowService shadowService;

	private Player controlled;

	private Image fogImage;

	public RenderService(GameService game, ShadowService shadowService, Player controlled) {
		this.game = game;
		this.shadowService = shadowService;
		this.controlled = controlled;
	}

	public void UpdateControlledPlayer(Player controlled) {
		this.controlled = controlled;
	}

	public void OnLoad(LoadingContext context) {
		fogImage = context.LoadImage(Paths.AssetsPath("shadow.png"));
	}

	private Color GetLightColor(Color col){
		return new Color(
			(byte)System.Math.Min(col.Red+70, 255),
			(byte)System.Math.Min(col.Green+70, 255),
			(byte)System.Math.Min(col.Blue+70, 255));
	}

	public void OnDraw(DrawingContext context) {

		foreach (var p in game.Players) {
			if (p.Health == -1)
				continue;
			var col = p.PlayerUUID == controlled.PlayerUUID ? Color.BLUE : Color.RED;
			context.DrawCircle(new Circle(p.Pos, Player.RADIUS), col);
			var r = Player.RADIUS * 0.8;
			context.DrawCircle(new Circle(p.Pos, r), GetLightColor(col));
			r *= (double)p.Health / Player.MAX_HEALTH;
			context.DrawCircle(new Circle(p.Pos, r), col);

			if (Constants.DEBUG_DRAW) {
				context.DrawRectangle(new Rect(p.Pos, 5, 5), new Color(167, 245, 66));
				var mp = p.Pos.Add(p.MoveDir.Scl(30.0));
				context.DrawLine(p.Pos, mp, new Color(232, 44, 207));
				var lp = p.Pos.Add(p.LookDir.Scl(30));
				context.DrawLine(p.Pos, lp, new Color(49, 245, 39));
			}
		}

		double alpha = game.GetBulletTickAlpha();
		foreach (var b in game.Bullets) {
			if (b.Lifetime == -1)
				continue;
			//var drawPos = b.Pos.Add(b.Dir.Scl(b.Speed * alpha)).Sub(new V ector3d(b.WIDTH, b.WIDTH, 0));
			var drawPos = b.Pos.Sub(new Vector3d(b.WIDTH, b.WIDTH, 0));
			context.DrawCircle(new Circle(drawPos, 5.0), Color.BLACK);
		}

		shadowService.UpdateShadows(game.GetPlayerById(controlled.PlayerUUID));

		Color FullOpacityShadow = new Color(50, 50, 50, 255);
		Color NoOpacityShadow = new Color(50, 50, 50, 0);

		foreach (var s in shadowService.Shadows) {
			//context.DrawTriangle(s.FeatherTriangle1.P1, s.FeatherTriangle1.P2, s.FeatherTriangle1.P3, FullOpacityShadow, NoOpacityShadow, FullOpacityShadow);
			//context.DrawTriangle(s.FeatherTriangle2.P1, s.FeatherTriangle2.P2, s.FeatherTriangle2.P3, FullOpacityShadow, NoOpacityShadow, FullOpacityShadow);
			context.DrawQuad(s.CoreQuad, new Color(50,50,50));
		}

		foreach (var o in game.Map.Obstacles) {
			var col = o.type switch {
				0 => Color.DARK_GRAY,
				1 => Color.DARK_GRAY,
				2 => Color.DARK_GRAY,
				_ => Color.GREEN
			};
			context.DrawRectangle(new Rect(o.Pos.X, o.Pos.Y, o.WIDTH, o.HEIGHT), col);
		}
	}

}
