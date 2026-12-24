using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Vehicles;

internal static class CoreChecks
{
    // Registra o desenho sem precisar abrir uma janela do Raylib.
    private sealed class Probe : GameObject
    {
        public int Updates { get; private set; }
        public int Draws { get; private set; }
        public Vector2 CenterPixels { get; private set; }
        public float Scale { get; private set; }

        public Probe(bool active)
        {
            IsActive = active;
            PositionMeters = new Vector2(2, -1);
        }

        public override void Update(float deltaSeconds)
        {
            Updates++;
            PositionMeters += Vector2.UnitX * deltaSeconds;
        }

        public override void Draw(Vector2 centerPixels, float pixelsPerMeter)
        {
            Draws++;
            CenterPixels = centerPixels;
            Scale = pixelsPerMeter;
        }
    }

    public static void CheckWorld()
    {
        var active = new Probe(true);
        var inactive = new Probe(false);
        var car = new TestCar { Controls = new VehicleControls(true, false, 0f, false) };
        var world = new GameWorld(active, car, inactive);
        world.Update(0f);
        world.Update(0.25f);
        if (world.Cars.Length != 1 || world.Cars[0] != car || car.SpeedMetersPerSecond <= 0f
            || active.Updates != 1 || active.PositionMeters != new Vector2(2.25f, -1) || inactive.Updates != 0)
        {
            throw new InvalidOperationException("A coleção deve atualizar uma vez cada objeto ativo com o mesmo delta.");
        }

        car.LeaveTrack();
        world.Draw(new Vector2(320, 180), 8f);
        if (active.Draws != 1 || active.CenterPixels != new Vector2(338, 172) || active.Scale != 8f
            || inactive.Draws != 0 || active.PositionMeters != new Vector2(2.25f, -1))
        {
            throw new InvalidOperationException("O desenho deve respeitar a origem, a escala e a atividade dos objetos.");
        }
    }

    private static void Drive(TestCar car, VehicleControls controls, int frames, int fps)
    {
        car.Controls = controls;
        for (int frame = 0; frame < frames; frame++)
        {
            car.Update(1f / fps);
        }
    }

    public static void CheckPedals()
    {
        var car = new TestCar();
        Drive(car, new(true, false, 0f, false), 240, 60);
        float peak = car.SpeedMetersPerSecond;
        Drive(car, default, 30, 60);
        float coasting = car.SpeedMetersPerSecond;
        Drive(car, new(false, true, 0f, false), 30, 60);
        float braking = car.SpeedMetersPerSecond;
        if (MathF.Abs(peak - VehiclePhysics.MaxSpeedMetersPerSecond) > 0.001f
            || !(peak > coasting && coasting > braking && braking > 0f)
            || coasting - braking <= peak - coasting || car.IsReversing)
        {
            throw new InvalidOperationException("A frenagem deve superar a resistência sem engatar a ré imediatamente.");
        }

        Drive(car, new(false, true, 0f, false), 240, 60);
        if (!car.IsReversing || MathF.Abs(car.SpeedMetersPerSecond - VehiclePhysics.MaxReverseSpeedMetersPerSecond) > 0.001f)
        {
            throw new InvalidOperationException("O carro deve parar, inverter o sentido e respeitar o limite da ré.");
        }
    }

    public static void CheckDrift()
    {
        var reference = Turn(60, handbrake: true);
        foreach (int fps in new[] { 30, 60, 120 })
        {
            var normal = Turn(fps, handbrake: false);
            var drift = Turn(fps, handbrake: true);
            if (normal.GripLoss != 0f || !(drift.GripLoss > 0f && drift.SlipAngleRadians > normal.SlipAngleRadians))
            {
                throw new InvalidOperationException($"O freio de mão não aumentou o desvio na curva a {fps} FPS.");
            }
            bool sameTrajectory = Vector2.Distance(reference.PositionMeters, drift.PositionMeters) <= 0.001f
                && Vector2.Distance(reference.VelocityMetersPerSecond, drift.VelocityMetersPerSecond) <= 0.001f
                && MathF.Abs(reference.AngleRadians - drift.AngleRadians) <= 0.001f;
            if (!sameTrajectory)
            {
                throw new InvalidOperationException($"A trajetória do drift divergiu a {fps} FPS.");
            }

            Drive(drift, new(true, false, 0f, false), fps / 2, fps);
            if (!(drift.GripLoss < 0.05f && drift.SlipAngleRadians < 0.02f))
            {
                throw new InvalidOperationException($"O carro não recuperou aderência ao soltar o freio de mão a {fps} FPS.");
            }
        }
    }

    private static TestCar Turn(int fps, bool handbrake)
    {
        var car = new TestCar();
        Drive(car, new(true, false, 0f, false), 2 * fps, fps);
        Drive(car, new(true, false, 1f, handbrake), fps / 2, fps);
        return car;
    }
}
