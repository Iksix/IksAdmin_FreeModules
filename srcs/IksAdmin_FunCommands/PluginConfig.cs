using IksAdminApi;

namespace IksAdmin_FunCommands;

public class PluginConfig : PluginCFG<PluginConfig>
{
    public string DefaultFlag { get; set; } = "z";

    /// <summary>
    /// Возврат скоростей к дефолтным значениям в следующем раунде
    /// </summary>
    public bool CleanSpeed { get; set; } = true;
    public bool CleanScale { get; set; } = true;
    public bool CleanShootSpeed { get; set; } = true;
    public bool CleanCustomDamage { get; set; } = true;
    public bool CleanAddDamage { get; set; } = true;
    public bool CleanNoclip { get; set; } = true;
    public bool CleanNoRecoil { get; set; } = true;
    public bool CleanTeleportOnPing { get; set; } = true;

    public bool CleanAllWeapon { get; set; } = true;
    public List<string> WeaponsToRemove { get; set; } = new List<string>
    {
        "deagle", "elite", "fiveseven", "glock", "ak47", "aug", "awp",
        "famas", "g3sg1", "galilar", "m249", "m4a1",
        "mac10", "p90", "mp5sd", "ump45", "xm1014", "bizon", "mag7",
        "negev", "sawedoff", "tec9", "hkp2000", "mp7", "mp9", "nova",
        "p250", "scar20", "sg556", "ssg08", "m4a1_silencer", "usp_silencer",
        "cz75a", "revolver", "flashbang", "hegrenade", "smokegrenade",
        "molotov", "decoy", "incgrenade", "taser", "healthshot"
    };

    public bool EnableHeight { get; set; } = true;


    public int MoneyMin { get; set; } = 0;
    public int MoneyMax { get; set; } = 99999;

    public int HpMin { get; set; } = 1;
    public int HpMax { get; set; } = 99999;

    public float SpeedMin { get; set; } = 1;
    public float SpeedMax { get; set; } = 5.5f;

    public float ScaleMin { get; set; } = 0.2f;
    public float ScaleMax { get; set; } = 5;

    public float ShootSpeedMin { get; set; } = 0.1f;
    public float ShootSpeedMax { get; set; } = 5;

    public float CustomDamageMin { get; set; } = 0.1f;
    public float CustomDamageMax { get; set; } = 9999;

    public float AddDamageMin { get; set; } = 0.1f;
    public float AddDamageMax { get; set; } = 100;

    public int AmmoMin { get; set; } = 0;
    public int AmmoMax { get; set; } = 9999;

    public int PingTpMin { get; set; } = 0;
    public int PingTpMax { get; set; } = 99;

    public int SaveTpLimitSymbol { get; set; } = 10;

    public ChangeMapConfig ChangeMap { get; set; } = new();

    public class ChangeMapConfig
    {
        public Dictionary<string, string> Maps { get; set; } = new()
        {
        { "1111111111", "Название 1" },
        { "2222222222", "Название 2" }
        };

        public int MaxTimer { get; set; } = 30;
    }

}