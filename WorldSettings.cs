using System.IO;
using System.Text.Json;

namespace Sgg;

public class WorldSettings
{
    public static WorldSettings Instance { get; private set; } = new WorldSettings();

    public float Gravity { get; set; } = 2200f;
    public float MaxFallSpeed { get; set; } = 800f;
    public float Friction { get; set; } = 21f;
    public float JumpForce { get; set; } = 375f;
    public float MaxRunSpeed { get; set; } = 250;
    public float Acceleration { get; set; } = 35f;
    public float AirControl { get; set; } = 0.5f;
    public float CreaturePushForce { get; set; } = 125;

    public static void Load(string path = "settings.json")
    {
        if (!File.Exists(path))
            return;

        string json = File.ReadAllText(path);
        Instance = JsonSerializer.Deserialize<WorldSettings>(json) ;//?? new WorldSettings();
    }
}
