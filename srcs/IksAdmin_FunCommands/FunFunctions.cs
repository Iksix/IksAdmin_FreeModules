using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities;
using CounterStrikeSharp.API.Modules.Memory;
using CounterStrikeSharp.API.Modules.Memory.DynamicFunctions;
using CounterStrikeSharp.API.Modules.Utils;
using IksAdmin_FunCommands.Extensions;
using IksAdminApi;
using Microsoft.Extensions.Localization;
using System.Globalization;
using CounterStrikeSharp.API.Modules.Timers;
using System.Reflection;

namespace IksAdmin_FunCommands;

public class UserWeaponsSettings
{
    public Dictionary<string, float> CustomShootSpeed { get; set; } = [];

    /// <summary>
    /// В ивенте будет по формуле: CustomDamage
    /// </summary>
    public Dictionary<string, float> CustomDamage { get; set; } = [];

    /// <summary>
    /// В ивенте будет по формуле: Урон + CustomDamage
    /// </summary>
    public Dictionary<string, float> DamageBonus { get; set; } = [];

    public bool NoRecoil { get; set; } = false;
}

public static class FunFunctions
{
    private static readonly IIksAdminApi Api = AdminUtils.CoreApi;

    private static readonly IStringLocalizer Localizer = Main.StringLocalizer;

    /// <summary>
    /// Key = Slot <br/>
    /// Value = Speed
    /// </summary>
    private static readonly Dictionary<int, float> PlayersSpeed = [];

    /// <summary>
    /// Слоты игроков у которых включена функция телепорта на метку
    /// </summary>
    //public static readonly List<int> PlayersWithTeleportOnPing = [];

    /// <summary>
    /// Сохранённые позиции для телепорта <br/>
    /// Key = SteamId
    /// </summary>
    public static readonly Dictionary<string, Dictionary<string, TeleportPosition>> PlayersSavedTeleportPositions = [];

    public static readonly Dictionary<string, UserWeaponsSettings> PlayersWeaponsSettings = [];

    public static Dictionary<string, int> DefaultWeaponMaxAmmo = [];

    public static Dictionary<int, int> PlayersCountTeleportOnPing = new();

    public static bool HtmlActive;
    public static string HtmlMessage = string.Empty;

    public static string[] ValidWeapons =
    [
        "deagle", "elite", "fiveseven", "glock", "ak47", "aug", "awp", "famas", "g3sg1", "galilar", "m249", "m4a1",
        "mac10", "p90", "mp5sd", "ump45", "xm1014", "bizon", "mag7", "negev", "sawedoff", "tec9", "hkp2000", "mp7",
        "mp9", "nova", "p250", "scar20", "sg556", "ssg08", "m4a1_silencer", "usp_silencer", "cz75a", "revolver",
        "flashbang", "hegrenade", "smokegrenade", "molotov", "decoy", "incgrenade", "taser", "healthshot"
        /*"tagrenade",        "shield",
        "knife", "knifegg", "bayonet", "knife_flip", "knife_gut", "knife_karambit", "knife_m9_bayonet",
        "knife_tactical", "knife_falchion", "knife_survival_bowie", "knife_butterfly", "knife_push", "knife_ursus",
        "knife_gypsy_jackknife", "knife_stiletto", "knife_widowmaker", "knife_skeleton", "knife_outdoor", "knife_canis",
        "knife_cord", "knife_css"*/
    ];


    public static void RConVar(
        CCSPlayerController caller,
        CCSPlayerController target,
          string convar,
        string value,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        if (!ValidateTarget(caller, target, identityType))
            return;

        target.ReplicateConVar(convar, value);

        caller.Print(Localizer["Message.RConVar"].AReplace(["player"], [target.PlayerName]));
    }


    public static void Noclip(
        CCSPlayerController caller,
        CCSPlayerController target,
        IdentityType identityType = IdentityType.SteamId,
        bool? state = null
    )
    {
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        var pawn = target.PlayerPawn.Value;
        if (pawn == null) return;
        bool newState = state ?? (pawn.MoveType != MoveType_t.MOVETYPE_NOCLIP);

        pawn.MoveType = newState ? MoveType_t.MOVETYPE_NOCLIP : MoveType_t.MOVETYPE_WALK;
        Schema.SetSchemaValue(pawn.Handle, "CBaseEntity", "m_nActualMoveType", newState ? 8 : 2);
        Utilities.SetStateChanged(pawn, "CBaseEntity", "m_MoveType");

        var type = pawn.MoveType == MoveType_t.MOVETYPE_NOCLIP ?
        Localizer["Message.Noclip.On"] : Localizer["Message.Noclip.Off"];
        var messageForAll = Localizer["Message.Noclip"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, type]
        );
        Server.PrintToChatAll(messageForAll);

    }

    public static void TeleportToSavedPos(
        CCSPlayerController caller,
        CCSPlayerController target,
        string positionKey,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        var pawn = target.PlayerPawn.Value;
        if (pawn == null) return;

        if (!PlayersSavedTeleportPositions.TryGetValue(caller.GetSteamId(), out var positions))
        {
            caller.Print(Localizer["Error.UndefinedPosition"]);
            return;
        }

        if (!positions.TryGetValue(positionKey, out var position))
        {
            caller.Print(Localizer["Error.UndefinedPosition"]);
            return;
        }

        target.TeleportTo(position);

        var messageForAll = Localizer["Message.TeleportTo"].AReplace(
            ["admin", "player", "key"],
            [caller.PlayerName, target.PlayerName, positionKey]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SaveTeleportPosition(
        CCSPlayerController caller,
        string positionKey
    )
    {
        var origin = caller.Pawn.Value!.AbsOrigin!.Clone();
        var angle = caller.Pawn.Value!.AbsRotation!.Clone();

        if (!PlayersSavedTeleportPositions.ContainsKey(caller.GetSteamId()))
            PlayersSavedTeleportPositions[caller.GetSteamId()] = [];

        PlayersSavedTeleportPositions[caller.GetSteamId()][positionKey] = new TeleportPosition(origin, angle);

        caller.Print(Localizer["Message.PositionSaved"].AReplace(["key"], [positionKey]));
    }

    public static void TurnTeleportOnPing(
        CCSPlayerController caller,
        CCSPlayerController target,
        int decimals,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        if (!ValidateTarget(caller, target, identityType))
            return;
        PlayersCountTeleportOnPing[target.Slot] = decimals > 0 ? decimals : 0;
        var messageForAll = Localizer["Message.TurnTeleportOnPing"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, decimals]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void TeleportPlayerToPlayer(
    CCSPlayerController caller,
    CCSPlayerController target,
    CCSPlayerController target2,
    IdentityType identityType = IdentityType.SteamId
    )
    {
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        if (!ValidateAliveTarget(caller, target2, identityType))
            return;

        if (target == target2)
        {
            caller.Print(Localizer["Error.TeleportMe"]);
            return;
        }

        var targetPawn = target.PlayerPawn.Value;
        var target2Pawn = target2.PlayerPawn.Value;

        if (targetPawn == null || target2Pawn == null)
            return;

        var origin = target2Pawn.AbsOrigin?.Clone();
        var side = target2Pawn.AbsRotation?.Clone();

        if (origin == null || side == null)
            return;

        target.TeleportTo(new TeleportPosition(origin, side));

        var messageForAll = Localizer["Message.TeleportPlayerToPlayer"].AReplace(
                ["admin", "player", "player2"],
                [caller.PlayerName, target.PlayerName, target2.PlayerName]
            );
        Server.PrintToChatAll(messageForAll);
    }

    public static void TurnFreeze(
        CCSPlayerController caller,
        CCSPlayerController target,
        bool? state,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        var pawn = target.PlayerPawn.Value;
        if (pawn == null)
            return;

        bool stateFreeze = state ?? (pawn.MoveType != MoveType_t.MOVETYPE_OBSOLETE);

        if (stateFreeze)
        {
            target.PlayerPawn.Value!.Freeze();
            caller.Print(Localizer["Message.Freeze"].AReplace(
                ["admin", "player"],
                [caller.PlayerName, target.PlayerName]
            ));
        }
        else
        {
            target.PlayerPawn.Value!.Unfreeze();
            caller.Print(Localizer["Message.Unfreeze"].AReplace(
                ["admin", "player"],
                [caller.PlayerName, target.PlayerName]
            ));
        }
    }

    public static void GiveWeapon(
        CCSPlayerController caller,
        CCSPlayerController target,
        string weaponId,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        if (!ValidWeapons.Contains(weaponId))
        {
            caller.Print(Localizer["Error.WeaponNotFound"].AReplace(["value"], [weaponId]));
            return;
        }

        target.GiveNamedItem($"weapon_{weaponId}");

        var messageForAll = Localizer["Message.GiveWeapon"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, weaponId]
        );
        Server.PrintToChatAll(messageForAll);
    }
    public static void RemoveWeaponFromPlayer(CCSPlayerController caller, CCSPlayerController target, string weaponId)
    {
        if (!target.PawnIsAlive)
        {
            caller.Print(Localizer["Error.TargetMustBeAlive"]);
            return;
        }

        var weaponName = "weapon_" + weaponId;
        Utilities.RemoveItemByDesignerName(target, weaponName, true);

        var messageForAll = Localizer["Message.RemoveWeapon"].AReplace(["admin", "player", "value"], [caller.PlayerName, target.PlayerName, weaponId]);

        Server.PrintToChatAll(messageForAll);
    }
    public static void RemoveAllWeaponsFromPlayer(CCSPlayerController caller, CCSPlayerController target)
    {
        if (!target.PawnIsAlive)
        {
            caller.Print(Localizer["Error.TargetMustBeAlive"]);
            return;
        }

        foreach (var all_Weapon in ValidWeapons)
        {
            var weaponName = "weapon_" + all_Weapon;
            Utilities.RemoveItemByDesignerName(target, weaponName, true);
        }
        string allWeapons = Localizer["MenuOption.AllWeapons"];
        var messageForAll = Localizer["Message.RemoveWeapon"].AReplace(["admin", "player", "value"], [caller.PlayerName, target.PlayerName, allWeapons]);

        Server.PrintToChatAll(messageForAll);
    }

    public static void SetNoRecoil(CCSPlayerController caller, CCSPlayerController target, bool state, IdentityType identityType = IdentityType.SteamId)
    {
        if (target.IsBot) return;

        var settings = target.GetWeaponSettings();
        settings.NoRecoil = state;

        var type = settings.NoRecoil ? Localizer["Message.NoRecoil.On"] : Localizer["Message.NoRecoil.Off"];
        var messageForAll = Localizer["Message.NoRecoil"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, type]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetMoney(
        CCSPlayerController caller,
        CCSPlayerController target,
        int moneyAmount,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.MoneyMin;
        var max = Main.Config.MoneyMax;
        var amount = moneyAmount.ToString();
        if (!Menus.NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateTarget(caller, target, identityType))
            return;

        if (target.InGameMoneyServices == null)
        {
            caller.Print($"For some reason, set money for player {target.PlayerName} is impossible");
            return;
        }

        target.InGameMoneyServices.Account = moneyAmount;

        Utilities.SetStateChanged(target, "CCSPlayerController", "m_pInGameMoneyServices");
        var messageForAll = Localizer["Message.SetMoney"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, moneyAmount]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetSpeed(
        CCSPlayerController caller,
        CCSPlayerController target,
        float speed,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.SpeedMin;
        var max = Main.Config.SpeedMax;
        var amount = speed.ToString();
        if (amount == null)
        {
            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }
        if (!Menus.NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        target.SetSpeed(speed);

        var speedString = speed.ToString("0.#", CultureInfo.InvariantCulture);

        var messageForAll = Localizer["Message.SetSpeed"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, speedString]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetScale(
        CCSPlayerController caller,
        CCSPlayerController target,
        float scale,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.ScaleMin;
        var max = Main.Config.ScaleMax;
        var amount = scale.ToString();
        if (amount == null)
        {
            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }
        if (!Menus.NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        target.SetScale(scale);

        string scaleString;
        if (Main.Config.EnableHeight)
        {
            scaleString = Math.Round(scale * 160f).ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            scaleString = scale.ToString("0.#", CultureInfo.InvariantCulture);
        }

        var messageForAll = Localizer["Message.SetScale"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, scaleString]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void AddMoney(
        CCSPlayerController caller,
        CCSPlayerController target,
        int moneyAmount,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.MoneyMin;
        var max = Main.Config.MoneyMax;
        var amount = moneyAmount.ToString();
        if (!Menus.NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateTarget(caller, target, identityType))
            return;

        if (target.InGameMoneyServices == null)
        {
            caller.Print($"For some reason, set money for player {target.PlayerName} is impossible");
            return;
        }

        target.InGameMoneyServices.Account += Math.Abs(moneyAmount);

        Utilities.SetStateChanged(target, "CCSPlayerController", "m_pInGameMoneyServices");

        var messageForAll = Localizer["Message.AddMoney"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, moneyAmount]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void TakeMoney(
        CCSPlayerController caller,
        CCSPlayerController target,
        int moneyAmount,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.MoneyMin;
        var max = Main.Config.MoneyMax;
        var amount = moneyAmount.ToString();
        if (!Menus.NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateTarget(caller, target, identityType))
            return;

        if (target.InGameMoneyServices == null)
        {
            caller.Print($"For some reason, set money for player {target.PlayerName} is impossible");
            return;
        }

        if (target.InGameMoneyServices.Account - Math.Abs(moneyAmount) < 0)
            target.InGameMoneyServices.Account = 0;
        else target.InGameMoneyServices.Account -= Math.Abs(moneyAmount);

        Utilities.SetStateChanged(target, "CCSPlayerController", "m_pInGameMoneyServices");

        var messageForAll = Localizer["Message.TakeMoney"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, moneyAmount]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetHp(
        CCSPlayerController caller,
        CCSPlayerController target,
        int health,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.HpMin;
        var max = Main.Config.HpMax;
        var amount = health.ToString();
        if (!Menus.NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        if (health < 1) health = 1;

        if (health > target.PlayerPawn.Value!.MaxHealth)
        {
            target.PlayerPawn.Value.MaxHealth = health;
            Utilities.SetStateChanged(target.PlayerPawn.Value, "CBaseEntity", "m_iMaxHealth");
        }


        target.PlayerPawn.Value.Health = health;

        Utilities.SetStateChanged(target.PlayerPawn.Value, "CBaseEntity", "m_iHealth");

        var messageForAll = Localizer["Message.SetHp"].AReplace(
            ["admin", "player", "value"],
            [caller.PlayerName, target.PlayerName, health]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetBonusDamage(
        CCSPlayerController caller,
        CCSPlayerController target,
        float? damageBonus,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.AddDamageMin;
        var max = Main.Config.AddDamageMax;
        var amount = damageBonus.ToString();
        if (amount == null)
        {
            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }
        if (!Menus.NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        if (target.IsBot) return;

        var weapon = target.GetActiveWeaponName();

        if (weapon == null)
        {
            caller.Print(Localizer["Error.MustHandleWeapon"]);
            return;
        }

        var settings = target.GetWeaponSettings();

        if (damageBonus == null)
        {
            settings.DamageBonus.Remove(weapon);

            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }

        settings.DamageBonus[weapon] = damageBonus.Value;

        var damageBonusString = damageBonus.Value.ToString("0.#", CultureInfo.InvariantCulture);
        var messageForAll = Localizer["Message.BonusDamage"].AReplace(
            ["admin", "player", "weapon", "value"],
            [caller.PlayerName, target.PlayerName, weapon, damageBonusString]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetMaxAmmo(
        CCSPlayerController caller,
        CCSPlayerController target,
        int? ammo,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        if (ammo == null)
        {
            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }
        var min = Main.Config.AmmoMin;
        var max = Main.Config.AmmoMax;
        var amount = ammo.ToString();
        if (amount == null)
        {
            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }
        if (!Menus.NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        if (target.IsBot) return;
        var weapon = target.GetActiveWeaponName();

        if (weapon == null)
        {
            caller.Print(Localizer["Error.MustHandleWeapon"]);
            return;
        }


        var weaponBase = target.GetActiveWeapon()!;


        if (!DefaultWeaponMaxAmmo.ContainsKey(weapon))
        {

            DefaultWeaponMaxAmmo[weapon] = weaponBase.VData!.MaxClip1;
        }

        weaponBase.SetMaxAmmo(ammo);

        var messageForAll = Localizer["Message.MaxAmmo"].AReplace(
            ["admin", "player", "weapon", "value"],
            [caller.PlayerName, target.PlayerName, weapon, ammo]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetCustomDamage(
        CCSPlayerController caller,
        CCSPlayerController target,
        float? damage,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.CustomDamageMin;
        var max = Main.Config.CustomDamageMax;
        var amount = damage.ToString();
        if (amount == null)
        {
            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }
        if (!Menus.NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        if (target.IsBot) return;

        var weapon = target.GetActiveWeaponName();

        if (weapon == null)
        {
            caller.Print(Localizer["Error.MustHandleWeapon"]);
            return;
        }

        var settings = target.GetWeaponSettings();

        if (damage == null)
        {
            settings.CustomDamage.Remove(weapon);

            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }

        settings.CustomDamage[weapon] = damage.Value;

        var damageString = damage.Value.ToString("0.#", CultureInfo.InvariantCulture);
        var messageForAll = Localizer["Message.CustomDamage"].AReplace(
            ["admin", "player", "weapon", "value"],
            [caller.PlayerName, target.PlayerName, weapon, damageString]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void SetShootSpeed(
        CCSPlayerController caller,
        CCSPlayerController target,
        float? shotSpeed,
        IdentityType identityType = IdentityType.SteamId
    )
    {
        var min = Main.Config.ShootSpeedMin;
        var max = Main.Config.ShootSpeedMax;
        var amount = shotSpeed.ToString();
        if (amount == null)
        {
            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }
        if (!Menus.NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            return;
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        if (target.IsBot) return;

        var weapon = target.GetActiveWeaponName();

        if (weapon == null)
        {
            caller.Print(Localizer["Error.MustHandleWeapon"]);
            return;
        }

        var settings = target.GetWeaponSettings();

        if (shotSpeed == null)
        {
            settings.CustomShootSpeed.Remove(weapon);

            caller.Print(Localizer["Error.NoHandle"]);
            return;
        }

        settings.CustomShootSpeed[weapon] = shotSpeed.Value;

        var shotSpeedString = shotSpeed.Value.ToString("0.#", CultureInfo.InvariantCulture);
        var messageForAll = Localizer["Message.ShootSpeed"].AReplace(
            ["admin", "player", "weapon", "value"],
            [caller.PlayerName, target.PlayerName, weapon, shotSpeedString]
        );
        Server.PrintToChatAll(messageForAll);
    }

    public static void Slap(
        CCSPlayerController caller,
        CCSPlayerController target,
        IdentityType identityType = IdentityType.SteamId,
        int force = 1, int damage = 0
    )
    {
        if (!ValidateAliveTarget(caller, target, identityType))
            return;

        var pawn = target.PlayerPawn.Value;
        if (pawn!.LifeState != (int)LifeState_t.LIFE_ALIVE)
            return;

        /* Teleport in a random direction - thank you, Mani!*/
        /* Thank you AM & al!*/
        var random = new Random();
        var vel = new Vector(pawn.AbsVelocity.X, pawn.AbsVelocity.Y, pawn.AbsVelocity.Z);

        vel.X += ((random.Next(180) + 50) * ((random.Next(2) == 1) ? -1 : 1));
        vel.Y += ((random.Next(180) + 50) * ((random.Next(2) == 1) ? -1 : 1));
        vel.Z += 300;

        pawn.AbsVelocity.X = vel.X * force;
        pawn.AbsVelocity.Y = vel.Y * force;
        pawn.AbsVelocity.Z = vel.Z * force;

        target.ExecuteClientCommand("play sounds/ui/panorama/music_equip_01.vsnd");
        var messageForAll = Localizer["Message.Slap"].AReplace(
            ["admin", "player"],
            [caller.PlayerName, target.PlayerName]
        );
        Server.PrintToChatAll(messageForAll);

        if (damage <= 0)
            return;

        pawn.Health -= damage;
        Utilities.SetStateChanged(pawn, "CBaseEntity", "m_iHealth");

        if (pawn.Health <= 0)
            pawn.CommitSuicide(true, true);
    }


    public static void OnTick()
    {
        if (!HtmlActive)
            return;

        foreach (var player in PlayersUtils.GetOnlinePlayers())
        {
            player.PrintToCenterHtml(HtmlMessage);
        }
    }

    private static CounterStrikeSharp.API.Modules.Timers.Timer? changeMapTimer;
    private static bool GlobalMapTimerOn = false;
    public static void ChangeMap(CCSPlayerController caller, string idMap, int? timer)
    {
        if (GlobalMapTimerOn)
        {
            caller.Print(Localizer["Error.ChangeMapTimer"]);
            return;
        }

        if (!Main.Config.ChangeMap.Maps.ContainsKey(idMap))
        {
            caller.Print(Localizer["Error.ChangeMap"]);
            return;
        }

        var maxTimer = Main.Config.ChangeMap.MaxTimer;
        if (timer == null || timer < 0 || timer > maxTimer)
        {
            caller.Print(Localizer["Error.InvalidTimer"].AReplace(["MaxTimer"], [maxTimer]));
            return;
        }

        string mapName = Main.Config.ChangeMap.Maps[idMap];
        int secondsLeft = timer.Value;

        GlobalMapTimerOn = true;

        changeMapTimer = new CounterStrikeSharp.API.Modules.Timers.Timer(1.0f, () =>
        {
            if (secondsLeft <= 0)
            {
                HtmlMessage = string.Empty;
                HtmlActive = false;

                changeMapTimer?.Kill();
                changeMapTimer = null;
                GlobalMapTimerOn = false;

                Server.ExecuteCommand($"host_workshop_map {idMap}");
                return;
            }

            HtmlActive = true;
            HtmlMessage = Localizer["HtmlMessage.ChangeMapTimer"].AReplace(["time", "map"], [secondsLeft, mapName]);

            secondsLeft--;
        }, CounterStrikeSharp.API.Modules.Timers.TimerFlags.REPEAT);

        var messageForAll = Localizer["Message.ChangeMap"].AReplace(
            ["admin", "map", "value"],
            [caller.PlayerName, mapName, secondsLeft]
        );

        Server.PrintToChatAll(messageForAll);
    }


    private static bool ValidateTarget(
        CCSPlayerController caller,
        CCSPlayerController? target,
        IdentityType identityType
    )
    {
        if (target == null || !target.IsValid)
        {
            if (identityType is IdentityType.Name or IdentityType.UserId or IdentityType.SteamId)
                caller.Print(Localizer["Error.TargetNotFound"]);

            return false;
        }

        if (!target.IsBot && !Api.CanDoActionWithPlayer(caller.GetSteamId(), target.GetSteamId()))
        {
            if (identityType is IdentityType.Name or IdentityType.UserId or IdentityType.SteamId)
                caller.Print(Localizer["Error.NotEnoughPermission"].AReplace(["player"], [target.PlayerName]));

            return false;
        }

        return true;
    }

    private static bool ValidateAliveTarget(
        CCSPlayerController caller,
        CCSPlayerController? target,
        IdentityType identityType
    )
    {
        if (!ValidateTarget(caller, target, identityType))
            return false;

        if (!target!.PawnIsAlive)
        {
            if (identityType is IdentityType.Name or IdentityType.UserId or IdentityType.SteamId)
                caller.Print(Localizer["Error.TargetMustBeAlive"]);

            return false;
        }

        return true;
    }


    public static HookResult OnPlayerHurt(EventPlayerHurt @event, GameEventInfo info)
    {
        var player = @event.Userid;

        if (player == null || !player.PawnIsAlive) return HookResult.Continue;

        var slot = player.Slot;

        if (!PlayersSpeed.TryGetValue(slot, out var speed)) return HookResult.Continue;

        player.SetSpeed(speed);

        return HookResult.Continue;
    }

    public static HookResult OnRoundEnd(EventRoundEnd @event, GameEventInfo info)
    {
        if (Main.Config.CleanSpeed)
            foreach (var player in Utilities.GetPlayers())
            {
                player.SetSpeed(1f);
            }

        if (Main.Config.CleanScale)
        {
            foreach (var player in Utilities.GetPlayers())
            {
                player.SetScale(1f);
            }
        }

        if (Main.Config.CleanShootSpeed)
            foreach (var settings in PlayersWeaponsSettings.Values) settings.CustomShootSpeed.Clear();

        if (Main.Config.CleanCustomDamage)
            foreach (var settings in PlayersWeaponsSettings.Values) settings.CustomDamage.Clear();

        if (Main.Config.CleanAddDamage)
            foreach (var settings in PlayersWeaponsSettings.Values) settings.DamageBonus.Clear();

        if (Main.Config.CleanNoRecoil)
            foreach (var settings in PlayersWeaponsSettings.Values) settings.NoRecoil = false;

        if (Main.Config.CleanNoclip)
        {
            foreach (var player in Utilities.GetPlayers())
            {
                if (!player.PawnIsAlive) continue;

                var pawn = player.PlayerPawn.Value!;
                pawn.MoveType = MoveType_t.MOVETYPE_WALK;
                Schema.SetSchemaValue(pawn.Handle, "CBaseEntity", "m_nActualMoveType", 2);
                Utilities.SetStateChanged(pawn, "CBaseEntity", "m_MoveType");
            }
        }

        if (Main.Config.CleanAllWeapon)
        {
            foreach (var player in Utilities.GetPlayers())
            {
                if (!player.PawnIsAlive) continue;

                foreach (var cfgWeapon in Main.Config.WeaponsToRemove)
                {
                    string weaponName = "weapon_" + cfgWeapon;
                    Utilities.RemoveItemByDesignerName(player, weaponName, true);
                }
            }
        }
        if (Main.Config.CleanTeleportOnPing)
        {
            PlayersCountTeleportOnPing.Clear();
        }
        return HookResult.Continue;
    }

    public static HookResult OnPlayerPing(EventPlayerPing @event, GameEventInfo info)
    {
        var player = @event.Userid;

        if (player == null || !player.IsValid || player.IsBot || !player.PawnIsAlive)
            return HookResult.Continue;

        if (!PlayersCountTeleportOnPing.TryGetValue(player.Slot, out var decimalsPlayerPingTp))
            return HookResult.Continue;

        if (decimalsPlayerPingTp == 0)
            return HookResult.Continue;

        var valueTeleport = decimalsPlayerPingTp - 1;
        PlayersCountTeleportOnPing[player.Slot] = valueTeleport;
        player.Print(Localizer["Message.ValueTeleportOnPing"].AReplace(["value"], [valueTeleport]));

        var vector = new Vector(@event.X, @event.Y, @event.Z);

        player.PlayerPawn.Value!.Teleport(vector);

        info.DontBroadcast = true;
        return HookResult.Stop;
    }

    public static void OnClientDisconnect(int playerSlot)
    {
        PlayersSpeed.Remove(playerSlot);
        PlayersCountTeleportOnPing.Remove(playerSlot);

        var player = Utilities.GetPlayerFromSlot(playerSlot);

        if (player == null || player.AuthorizedSteamID == null) return;

        PlayersWeaponsSettings.Remove(player.GetSteamId());
    }

    public static HookResult OnTakeDamage(DynamicHook hook)
    {

        var entity = hook.GetParam<CEntityInstance>(0);
        var info = hook.GetParam<CTakeDamageInfo>(1);

        if (!entity.IsValid || !info.Attacker.IsValid)
            return HookResult.Continue;

        if (entity.DesignerName != "player" && info.Attacker.Value?.DesignerName != "player")
            return HookResult.Continue;

        CCSPlayerPawn? playerPawn = entity.As<CCSPlayerPawn>();
        CCSPlayerPawn? attackerPawn = info.Attacker.Value?.As<CCSPlayerPawn>();

        if (attackerPawn == null) return HookResult.Continue;

        CCSPlayerController? player = playerPawn.OriginalController.Value;
        CCSPlayerController? attacker = attackerPawn.OriginalController.Value;

        if (player == null) return HookResult.Continue;
        if (attacker == null || attacker.AuthorizedSteamID == null) return HookResult.Continue;

        var settings = attacker.GetWeaponSettings();

        var weapon = attacker.GetActiveWeaponName();

        if (weapon == null) return HookResult.Continue;

        if (settings.CustomDamage.TryGetValue(weapon, out var customDamage))
        {
            info.Damage = customDamage;
        }
        else if (settings.DamageBonus.TryGetValue(weapon, out var damageBonus))
        {
            info.Damage += damageBonus;
        }

        return HookResult.Continue;
    }

    public static HookResult OnWeaponFire(EventWeaponFire @event, GameEventInfo info)
    {
        var player = @event.Userid;

        if (player == null || !player.IsValid || player.IsBot || player.AuthorizedSteamID == null) return HookResult.Continue;

        var weaponName = @event.Weapon;
        var settings = player.GetWeaponSettings();

        if (settings.NoRecoil)
        {
            Server.NextFrame(() =>
            {
                NoRecoil(player);
            });
        }

        if (!settings.CustomShootSpeed.TryGetValue(weaponName, out var speed))
            return HookResult.Continue;

        Server.NextFrame(() =>
        {
            var weapon = player.GetActiveWeapon();

            var tickCount = Server.TickCount;

            int rateOfFire;

            int nextTickAttack = weapon!.NextPrimaryAttackTick;

            rateOfFire = nextTickAttack - tickCount;

            rateOfFire = (int)(rateOfFire / speed);
            weapon.NextPrimaryAttackTick = tickCount + rateOfFire + 1;

            Utilities.SetStateChanged(weapon, "CBasePlayerWeapon", "m_nNextPrimaryAttackTick");
            if (settings.NoRecoil)
            {
                NoRecoil(player);
            }
        });

        return HookResult.Continue;
    }

    public static void OnClientAuthorized(int playerSlot, SteamID steamId)
    {
        PlayersWeaponsSettings[steamId.SteamId64.ToString()] = new();
    }

    public static void NoRecoil(CCSPlayerController client)
    {
        if (client == null! || client.IsBot || !client.PawnIsAlive)
        {
            return;
        }
        try
        {
            var weapon = client.PlayerPawn.Value?.WeaponServices?.ActiveWeapon.Value;

            if (weapon == null) return;

            var weaponBase = new CCSWeaponBase(weapon.Handle);

            if (!weaponBase.IsValid) return;

            var weaponData = weaponBase.VData!;
            weaponBase.FlRecoilIndex = 0;
            weaponBase.IRecoilIndex = 0;
            weaponBase.AccuracyPenalty = 0;
            weaponData.InaccuracyFire.Values[0] = 0;
            weaponData.InaccuracyFire.Values[1] = 0;
            weaponData.InaccuracyMove.Values[0] = 0;
            weaponData.InaccuracyLand.Values[0] = 0;
            weaponData.InaccuracyJump.Values[0] = 0;
            weaponData.InaccuracyMove.Values[1] = 0;
            weaponData.InaccuracyLand.Values[1] = 0;
            weaponData.InaccuracyJump.Values[1] = 0;

            var checkpawn = client.PlayerPawn.Value;
            if (checkpawn == null) return;

            checkpawn.AimPunchAngle.X = 0;
            checkpawn.AimPunchAngle.Y = 0;
            checkpawn.AimPunchAngle.Z = 0;
            checkpawn.AimPunchAngleVel.X = 0;
            checkpawn.AimPunchAngleVel.Y = 0;
            checkpawn.AimPunchAngleVel.Z = 0;

            Server.NextFrame(() =>
            {
                Utilities.SetStateChanged(checkpawn, "CCSPlayerPawn", "m_aimPunchAngle");
                Utilities.SetStateChanged(checkpawn, "CCSPlayerPawn", "m_aimPunchAngleVel");


                Utilities.SetStateChanged(weaponBase, "CCSWeaponBase", "m_flRecoilIndex");
                Utilities.SetStateChanged(weaponBase, "CCSWeaponBase", "m_flRecoilIndex");
                Utilities.SetStateChanged(weaponBase, "CCSWeaponBase", "m_fAccuracyPenalty");
            });
        }
        catch (Exception e)
        {
            Console.WriteLine(e.ToString());
            throw;
        }
    }
}