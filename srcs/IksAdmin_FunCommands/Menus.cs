using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using IksAdmin_FunCommands.Extensions;
using IksAdminApi;
using Microsoft.Extensions.Localization;
using System.Globalization;

namespace IksAdmin_FunCommands;

public static class Menus
{
    private static readonly IIksAdminApi Api = AdminUtils.CoreApi;
    private static readonly IStringLocalizer Localizer = Main.StringLocalizer;

    public static void OpenFunMenu(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu(
            "fun_commands",
            Localizer["MenuTitle.FunCommands"],
            backMenu: backMenu
            );

        // menu.AddMenuOption("rconvar", Localizer["MenuOption.RConVar"],
        //     (_, _) => { RConVar(caller, menu); },
        //      viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.rconvar"));

        menu.AddMenuOption("noclip", Localizer["MenuOption.Noclip"],
            (_, _) => { Noclip(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.noclip"));

        menu.AddMenuOption("slap", Localizer["MenuOption.Slap"],
            (_, _) => { Slap(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.slap"));

        menu.AddMenuOption("set_money", Localizer["MenuOption.SetMoney"],
            (_, _) => { SetMoney(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.set_money"));

        menu.AddMenuOption("add_money", Localizer["MenuOption.AddMoney"],
            (_, _) => { AddMoney(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.set_money"));

        menu.AddMenuOption("take_money", Localizer["MenuOption.TakeMoney"],
            (_, _) => { TakeMoney(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.set_money"));

        menu.AddMenuOption("set_hp", Localizer["MenuOption.SetHp"],
            (_, _) => { SetHp(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.hp"));

        menu.AddMenuOption("set_speed", Localizer["MenuOption.SetSpeed"],
            (_, _) => { SetSpeed(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.speed"));

        menu.AddMenuOption("set_scale", Localizer["MenuOption.SetScale"],
            (_, _) => { SetScale(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.scale"));

        menu.AddMenuOption("save_position", Localizer["MenuOption.SavePosition"],
            (_, _) => { SavePosition(caller, backMenu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.tp"));

        menu.AddMenuOption("teleport", Localizer["MenuOption.Teleport"],
            (_, _) => { Teleport(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.tp"),
            disabled: !FunFunctions.PlayersSavedTeleportPositions.ContainsKey(caller.GetSteamId()));

        menu.AddMenuOption("tp_playertoplayer", Localizer["MenuOption.TpPlayerToPlayer"],
            (_, _) => { TeleportPlayerToPlayer(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.playertp"));

        menu.AddMenuOption("pingtp", Localizer["MenuOption.PingTp"],
            (_, _) => { TurnPingTp(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.pingtp"));

        menu.AddMenuOption("shootspeed", Localizer["MenuOption.SetShootSpeed"],
            (_, _) => { SetShootSpeed(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.shootspeed"));

        menu.AddMenuOption("custom_damage", Localizer["MenuOption.SetCustomDamage"],
            (_, _) => { SetCustomDamage(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.set_damage"));

        menu.AddMenuOption("add_damage", Localizer["MenuOption.SetBonusDamage"],
            (_, _) => { SetBonusDamage(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.add_damage"));

        menu.AddMenuOption("max_ammo", Localizer["MenuOption.SetMaxAmmo"],
            (_, _) => { SetMaxAmmo(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.max_ammo"));

        menu.AddMenuOption("no_recoil", Localizer["MenuOption.SetNoRecoil"],
            (_, _) => { SetNoRecoil(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.no_recoil"));

        menu.AddMenuOption("freeze", Localizer["MenuOption.Freeze"],
            (_, _) => { Freeze(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.freeze"));

        menu.AddMenuOption("give", Localizer["MenuOption.GiveWeapon"],
            (_, _) => { GiveWeapon(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.give"));

        menu.AddMenuOption("map", Localizer["MenuOption.ChangeMap"],
            (_, _) => { ChangeMap(caller, menu); },
            viewFlags: AdminUtils.GetCurrentPermissionFlags("fun_commands.changemap"));

        menu.Open(caller);
    }

    public static class NumberParserInt
    {
        public static bool TryParseIntInRange(CCSPlayerController caller, string amount,
        int min, int max, IStringLocalizer localizer, out int decimals)
        {
            decimals = 1;
            if (!int.TryParse(amount, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimals))
            {
                caller.Print(Localizer["Error.InvalidNumber"]);
                return false;
            }
            if (decimals < min || decimals > max)
            {
                caller.Print(Localizer["Error.InvalidRange"].AReplace(["min", "max"], [min, max]));
                return false;
            }
            return true;
        }
    }

    public static class NumberParserFloat
    {
        public static bool TryParseFloatInRange(CCSPlayerController caller, string amount,
        float min, float max, IStringLocalizer localizer, out float decimals)
        {
            decimals = 1;
            if (!float.TryParse(amount.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out decimals))
            {
                caller.Print(Localizer["Error.InvalidNumber"]);
                return false;
            }
            var parts = amount.Split(new[] { '.', ',' });
            if (parts.Length == 2 && parts[1].Length > 1)
            {
                caller.Print(Localizer["Error.TooManyDecimals"]);
                return false;
            }
            if (decimals < min || decimals > max)
            {
                caller.Print(Localizer["Error.InvalidRange"].AReplace(["min", "max"], [min, max]));
                return false;
            }
            return true;
        }
    }

    private static void SetMoney(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.MoneyMin;
        var max = Main.Config.MoneyMax;
        caller.Print(Localizer["Request.MoneyAmount"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimals]));
            OpenSelectPlayer(caller, "set_money", "MenuOption.SetMoney", (target, _) =>
            {
                try
                {
                    FunFunctions.SetMoney(caller, target.Controller!, int.Parse(amount));
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }
            }, backMenu: backMenu);

        });

    }

    private static void SavePosition(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var max = Main.Config.SaveTpLimitSymbol;

        caller.Print(Localizer["Request.PositionKey"].AReplace(["max"], [max.ToString()]));

        Api.HookNextPlayerMessage(caller, key =>
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                caller.Print(Localizer["Error.NoHandle"]);
                return;
            }
            if (key.Length > max)
            {
                caller.Print(Localizer["Error.InvalidTpSymbol"].AReplace(["max"], [max.ToString()]));
                return;
            }
            try
            {
                FunFunctions.SaveTeleportPosition(caller, key);
                OpenFunMenu(caller, backMenu);
            }
            catch
            {
                caller.Print(Localizer["Error.TargetNotFound"]);
                return;
            }

        });
    }

    private static void TurnPingTp(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.PingTpMin;
        var max = Main.Config.PingTpMax;
        caller.Print(Localizer["Request.TurnTeleportOnPing"].AReplace(new[] { "min", "max" }, new object[] { min, max }));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;

            if (!NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
                return;

            void PlayerPingTp()
            {
                var menu = Api.CreateMenu("select_tp_position", Localizer["MenuTitle.SelectPosition"], backMenu: backMenu);

                menu.AddMenuOption("special_targets", Localizer["MenuOption.SpecialTargets"], (_, _) =>
                {
                    OpenSelectMultiAliveTargets(caller, "noclip", "MenuOption.Noclip", target =>
                        {
                            try
                            {
                                FunFunctions.TurnTeleportOnPing(caller, target, decimals);
                                PlayerPingTp();
                            }
                            catch
                            {
                                caller.Print(Localizer["Error.TargetNotFound"]);
                            }
                        }, includeBots: true, backMenu: menu
                    );
                });

                foreach (var target in PlayersUtils.GetOnlinePlayers())
                {
                    if (!Api.CanDoActionWithPlayer(caller.GetSteamId(), target.GetSteamId()))
                        continue;


                    FunFunctions.PlayersCountTeleportOnPing.TryGetValue(target.Slot, out var decimalsPlayerPingTp);

                    string SelectPlayerPingTp = decimalsPlayerPingTp > 0
                    ? $"{decimalsPlayerPingTp} {target.PlayerName}"
                    : $"{Localizer["MenuOption.Off"]} {target.PlayerName}";

                    menu.AddMenuOption(target.GetSteamId(), SelectPlayerPingTp, (CCSPlayerController caller2, IDynamicMenuOption menuOption) =>
                    {
                        try
                        {
                            FunFunctions.TurnTeleportOnPing(caller, target, decimals);
                            PlayerPingTp();
                        }
                        catch
                        {
                            caller.Print(Localizer["Error.TargetNotFound"]);
                        }
                    });
                }

                menu.Open(caller);
            }

            PlayerPingTp();
        });
    }


    private static void Teleport(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        OpenSelectAlivePlayer(caller, "teleport", "MenuOption.Teleport", backMenu, target =>
        {
            OpenSelectPositionMenu(caller, target, backMenu);
        });
    }

    private static void TeleportPlayerToPlayer(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        OpenSelectAlivePlayer(caller, "tp_player_to_player_1", "MenuOption.TeleportPlayer", backMenu, target =>
        {
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [target.PlayerName]));
            var menu = Api.CreateMenu("tp_player_to_player_2", Localizer["MenuOption.TeleportToPlayer"] + Localizer["MenuTitle.Live"], backMenu: backMenu);
            foreach (var player in PlayersUtils.GetOnlinePlayers(includeBots: true))
            {

                if (!player.PawnIsAlive) continue;
                if (player == target) continue;

                menu.AddMenuOption(player.Slot.ToString(), player.PlayerName, (_, _) =>
                {
                    try
                    {
                        var target2 = player;
                        FunFunctions.TeleportPlayerToPlayer(caller, target, target2);
                    }
                    catch
                    {
                        caller.Print(Localizer["Error.TargetNotFound"]);
                    }
                });
            }

            menu.Open(caller);
        }
        );
    }

    private static void Slap(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        if (!caller.IsValid || caller.IsBot)
            return;
        OpenSelectAlivePlayer(caller, "slap", "MenuOption.Slap", backMenu, target =>
        {
            try
            {
                FunFunctions.Slap(caller, target);
            }
            catch
            {
                caller.Print(Localizer["Error.TargetNotFound"]);
                return;
            }
        });
    }

    private static void OpenSelectPositionMenu(CCSPlayerController caller, CCSPlayerController target, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu("select_tp_position", Localizer["MenuTitle.SelectPosition"]);

        menu.BackAction = _ => { Teleport(caller, backMenu); };

        var positions = FunFunctions.PlayersSavedTeleportPositions[caller.GetSteamId()];

        foreach (var position in positions)
        {
            menu.AddMenuOption(position.Key, position.Key, (_, _) =>
            {
                if (!target.PawnIsAlive)
                {
                    caller.Print(Localizer[Localizer["Error.TargetMustBeAlive"]]);
                    return;
                }

                FunFunctions.TeleportToSavedPos(caller, target, position.Key);
            });
        }

        menu.Open(caller);
    }

    private static void SetShootSpeed(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.ShootSpeedMin;
        var max = Main.Config.ShootSpeedMax;
        var weapon = caller.GetActiveWeaponName();
        caller.Print(Localizer["Request.ShootSpeed"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            var decimalsString = decimals.ToString("0.#", CultureInfo.InvariantCulture);
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimalsString]));

            OpenSelectAlivePlayer(caller, "set_shootspeed", "MenuOption.SetShootSpeed", backMenu, target =>
            {
                if (weapon == null)
                {
                    caller.Print(Localizer["Error.MustHandleWeapon"]);
                    return;
                }

                try
                {
                    FunFunctions.SetShootSpeed(caller, target, amount == "default" ? null : decimals);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }

            }, includeBots: false);
        });
    }

    private static void SetCustomDamage(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.CustomDamageMin;
        var max = Main.Config.CustomDamageMax;
        var weapon = caller.GetActiveWeaponName();
        caller.Print(Localizer["Request.CustomDamage"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            var decimalsString = decimals.ToString("0.#", CultureInfo.InvariantCulture);
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimalsString]));

            OpenSelectAlivePlayer(caller, "set_custom_damage", "MenuOption.SetCustomDamage", backMenu, target =>
            {
                if (weapon == null)
                {
                    caller.Print(Localizer["Error.MustHandleWeapon"]);
                    return;
                }

                try
                {
                    FunFunctions.SetCustomDamage(caller, target, amount == "default" ? null : decimals);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }

            }, includeBots: false);
        });

    }

    private static void SetBonusDamage(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.AddDamageMin;
        var max = Main.Config.AddDamageMax;
        var weapon = caller.GetActiveWeaponName();
        caller.Print(Localizer["Request.BonusDamage"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            var decimalsString = decimals.ToString("0.#", CultureInfo.InvariantCulture);
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimalsString]));

            OpenSelectAlivePlayer(caller, "set_bonus_damage", "MenuOption.SetBonusDamage", backMenu, target =>
            {
                if (weapon == null)
                {
                    caller.Print(Localizer["Error.MustHandleWeapon"]);
                    return;
                }

                try
                {
                    FunFunctions.SetBonusDamage(caller, target, amount == "default" ? null : decimals);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }

            }, includeBots: false);
        });
    }

    private static void SetMaxAmmo(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.AmmoMin;
        var max = Main.Config.AmmoMax;
        var weapon = caller.GetActiveWeaponName();
        caller.Print(Localizer["Request.MaxAmmo"].AReplace(["min", "max"], [min, max]));
        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimals]));
            OpenSelectAlivePlayer(caller, "max_ammo", "MenuOption.SetMaxAmmo", backMenu, target =>
            {
                if (weapon == null)
                {
                    caller.Print(Localizer["Error.NoHandleWeapon"]);
                    return;
                }

                try
                {
                    FunFunctions.SetMaxAmmo(caller, target, amount == "default" ? null : decimals);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }

            }, includeBots: false);
        });

    }

    private static void SetHp(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.HpMin;
        var max = Main.Config.HpMax;
        caller.Print(Localizer["Request.HpAmount"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimals]));
            OpenSelectAlivePlayer(caller, "set_hp", "MenuOption.SetHp", backMenu, target =>
            {
                try
                {
                    FunFunctions.SetHp(caller, target, int.Parse(amount));
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }
            });
        });

    }

    private static void SetSpeed(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.SpeedMin;
        var max = Main.Config.SpeedMax;
        caller.Print(Localizer["Request.Speed"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            var decimalsString = decimals.ToString("0.#", CultureInfo.InvariantCulture);
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimalsString]));
            OpenSelectAlivePlayer(caller, "set_speed", "MenuOption.SetSpeed", backMenu, target =>
            {
                try
                {
                    FunFunctions.SetSpeed(caller, target, decimals);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }
            });
        });
    }

    private static void SetScale(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.ScaleMin;
        var max = Main.Config.ScaleMax;
        caller.Print(Localizer["Request.Scale"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserFloat.TryParseFloatInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }

            string decimalsString;
            if (Main.Config.EnableHeight)
            {
                decimalsString = Math.Round(decimals * 160f).ToString(CultureInfo.InvariantCulture);
                caller.Print(Localizer["MenuOption.SelectTargetScale"].AReplace
                (["value", "value2"], [decimals, decimalsString]));
            }
            else
            {
                decimalsString = decimals.ToString("0.#", CultureInfo.InvariantCulture);
                caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimalsString]));
            }

            OpenSelectAlivePlayer(caller, "set_scale", "MenuOption.SetScale", backMenu, target =>
            {
                try
                {
                    FunFunctions.SetScale(caller, target, decimals);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }
            });
        });
    }

    private static void AddMoney(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.MoneyMin;
        var max = Main.Config.MoneyMax;
        caller.Print(Localizer["Request.MoneyAmount"].AReplace(["min", "max"], [min, max])); ;

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimals]));
            OpenSelectPlayer(caller, "add_money", "MenuOption.AddMoney", (target, _) =>
            {
                try
                {
                    FunFunctions.AddMoney(caller, target.Controller!, int.Parse(amount));
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }

            }, backMenu: backMenu);
        });

    }

    private static void TakeMoney(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var min = Main.Config.MoneyMin;
        var max = Main.Config.MoneyMax;
        caller.Print(Localizer["Request.MoneyAmount"].AReplace(["min", "max"], [min, max]));

        Api.HookNextPlayerMessage(caller, amount =>
        {
            if (!caller.IsValid)
                return;
            if (!NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
            {
                return;
            }
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [decimals]));
            OpenSelectPlayer(caller, "take_money", "MenuOption.TakeMoney", (target, _) =>
            {
                try
                {
                    FunFunctions.TakeMoney(caller, target.Controller!, int.Parse(amount));
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }
            }, backMenu: backMenu);
        });
    }

    private static void SetNoRecoil(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu("select_player", Localizer["MenuOption.SetNoRecoil"], backMenu: backMenu);

        menu.AddMenuOption("special_targets", Localizer["MenuOption.SpecialTargets"], (_, _) =>
        {
            OpenSelectMultiAliveTargets(caller, "setNoRecoil", "MenuOption.SetNoRecoil", target =>
                {
                    try
                    {
                        var settings = target.GetWeaponSettings();
                        FunFunctions.SetNoRecoil(caller, target, !settings.NoRecoil);
                    }
                    catch
                    {
                        caller.Print(Localizer["Error.TargetNotFound"]);
                    }
                }, includeBots: true, backMenu: menu
            );
        });
        foreach (var target in PlayersUtils.GetOnlinePlayers())
        {
            if (!Api.CanDoActionWithPlayer(caller.GetSteamId(), target.GetSteamId()))
            {
                continue;
            }
            var settings = target.GetWeaponSettings();
            menu.AddMenuOption(target.GetSteamId(), (settings.NoRecoil ?
            Localizer["MenuOption.On"] : Localizer["MenuOption.Off"]) + target.PlayerName, (_, _) =>
            {
                try
                {
                    FunFunctions.SetNoRecoil(caller, target, !settings.NoRecoil);
                    SetNoRecoil(caller, backMenu);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }
            });
        }

        menu.Open(caller);
    }

    private static void Noclip(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu("select_noclip", Localizer["MenuOption.Noclip"] + Localizer["MenuTitle.Live"], backMenu: backMenu);

        menu.AddMenuOption("special_targets", Localizer["MenuOption.SpecialTargets"], (_, _) =>
        {
            OpenSelectMultiAliveTargets(caller, "noclip", "MenuOption.Noclip", target =>
                {
                    try
                    {
                        FunFunctions.Noclip(caller, target);
                    }
                    catch
                    {
                        caller.Print(Localizer["Error.TargetNotFound"]);
                    }
                }, includeBots: true, backMenu: menu
            );
        });
        foreach (var target in PlayersUtils.GetOnlinePlayers())
        {
            if (!Api.CanDoActionWithPlayer(caller.GetSteamId(), target.GetSteamId()))
                continue;

            var pawn = target.PlayerPawn.Value;
            if (pawn == null)
                continue;

            bool isNoclip = pawn.MoveType == MoveType_t.MOVETYPE_NOCLIP;

            menu.AddMenuOption(target.GetSteamId(),
                (isNoclip ? Localizer["MenuOption.On"] : Localizer["MenuOption.Off"]) + " " + target.PlayerName, (_, _) =>
                {
                    try
                    {
                        FunFunctions.Noclip(caller, target);
                        Noclip(caller, backMenu);
                    }
                    catch
                    {
                        caller.Print(Localizer["Error.TargetNotFound"]);
                        return;
                    }
                });
        }
        menu.Open(caller);
    }





    private static void Freeze(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu("freeze_select_player", Localizer["MenuOption.SetNoRecoil"], backMenu: backMenu);
        foreach (var target in PlayersUtils.GetOnlinePlayers())
        {
            if (!Api.CanDoActionWithPlayer(caller.GetSteamId(), target.GetSteamId()))
            {
                continue;
            }
            //var settings = target.GetWeaponSettings();
            var pawn = target.PlayerPawn.Value;
            if (pawn == null)
                continue;

            bool isFrozen = pawn.MoveType == MoveType_t.MOVETYPE_OBSOLETE;

            menu.AddMenuOption(target.GetSteamId(), (isFrozen ?
            Localizer["MenuOption.On"] : Localizer["MenuOption.Off"]) + target.PlayerName, (_, _) =>
            {
                try
                {
                    FunFunctions.TurnFreeze(caller, target, !isFrozen);
                    Freeze(caller, backMenu);
                }
                catch
                {
                    caller.Print(Localizer["Error.TargetNotFound"]);
                    return;
                }
            });
        }

        menu.Open(caller);
    }

    private static void GiveWeapon(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu("fc_weapon_action", Localizer["MenuOption.GiveWeapon"], backMenu: backMenu);

        menu.AddMenuOption("give_weapon_fc", Localizer["MenuOption.Action.GiveWeapon"], (_, _) =>
        {
            OpenGiveWeaponMenu(caller, backMenu);
        });

        menu.AddMenuOption("remove_weapon_fc", Localizer["MenuOption.Action.RemoveWeapon"], (_, _) =>
        {
            OpenRemoveWeaponMenu(caller, backMenu);
        });

        menu.Open(caller);
    }

    private static void OpenGiveWeaponMenu(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu("fc_select_weapon_give", Localizer["MenuOption.Action.GiveWeapon"], backMenu: backMenu);

        foreach (var weapon in FunFunctions.ValidWeapons)
        {
            menu.AddMenuOption(weapon, Localizer[weapon], (_, _) =>
            {
                caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [weapon]));

                OpenSelectAlivePlayer(caller, "give", "MenuOption.Action.GiveWeapon", backMenu, target =>
                    {
                        try
                        {
                            FunFunctions.GiveWeapon(caller, target, weapon);
                            OpenGiveWeaponMenu(caller, backMenu);
                        }
                        catch
                        {
                            caller.Print(Localizer["Error.TargetNotFound"]);
                        }
                    },
                    includeBots: true
                );
            });
        }

        menu.Open(caller);
    }
    private static void OpenRemoveWeaponMenu(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        var menu = Api.CreateMenu("fc_select_weapon_remove", Localizer["MenuOption.Action.RemoveWeapon"], backMenu: backMenu);

        menu.AddMenuOption("all", Localizer["MenuOption.AllWeapons"], (_, _) =>
        {
            string allWeapons = Localizer["MenuOption.AllWeapons"];
            caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [allWeapons]));

            OpenSelectAlivePlayer(caller, "remove_all", "MenuOption.Action.RemoveWeapon", backMenu, target =>
            {
                FunFunctions.RemoveAllWeaponsFromPlayer(caller, target);
            },
        includeBots: true
        );
        });
        foreach (var weapon in FunFunctions.ValidWeapons)
        {
            menu.AddMenuOption(weapon, Localizer[weapon], (_, _) =>
            {
                caller.Print(Localizer["MenuOption.SelectTarget"].AReplace(["value"], [weapon]));

                OpenSelectAlivePlayer(caller, "remove", "MenuOption.Action.RemoveWeapon", backMenu, target =>
                    {
                        try
                        {
                            FunFunctions.RemoveWeaponFromPlayer(caller, target, weapon);
                            OpenRemoveWeaponMenu(caller, backMenu);
                        }
                        catch
                        {
                            caller.Print(Localizer["Error.TargetNotFound"]);
                        }
                    },
                    includeBots: true
                );
            });
        }

        menu.Open(caller);
    }


    private static void ChangeMap(CCSPlayerController caller, IDynamicMenu? backMenu)
    {
        if (!caller.IsValid)
            return;

        var menu = Api.CreateMenu("change_map_select", Localizer["MenuOption.ChangeMap"], backMenu: backMenu);

        foreach (var map in Main.Config.ChangeMap.Maps)
        {
            var idMap = map.Key;        // 3256509802
            var mapName = map.Value;    // Аим редлайн

            menu.AddMenuOption(idMap, mapName, (_, _) =>
            {
                var min = 0;
                var max = Main.Config.ChangeMap.MaxTimer;
                caller.Print(Localizer["Request.ChangeMap"].AReplace(new[] { "min", "max" }, new object[] { min, max }));

                Api.HookNextPlayerMessage(caller, amount =>
                {
                    if (!caller.IsValid) 
                        return;
                    if (!NumberParserInt.TryParseIntInRange(caller, amount, min, max, Localizer, out var decimals))
                        return;
                    try
                    {
                        FunFunctions.ChangeMap(caller, idMap, decimals);
                        Api.CloseMenu(caller);
                    }
                    catch
                    {
                        caller.Print(Localizer["Error.TargetNotFound"]);
                    }
                });
            });
        }

        menu.Open(caller);
    }


    /*    private static void RConVar(CCSPlayerController caller, IDynamicMenu backMenu)
        {
            OpenSelectPlayer(caller, "rconvar", (target, _) =>
            {
                caller.Print(Localizer["Request.RConVar1"]);
                Api.HookNextPlayerMessage(caller, cvar =>
                {
                    caller.Print(Localizer["Request.RConVar2"]);
                    Main.Instance.AddTimer(0.2f, () =>
                    {
                        Api.HookNextPlayerMessage(caller, value =>
                        {
                            FunFunctions.RConVar(caller, target.Controller!, cvar, value);
                        });
                    });
                });
            }, backMenu: backMenu);
        }*/

    private static void OpenSelectAlivePlayer(CCSPlayerController caller, string prefix, string menuTitle, IDynamicMenu? backMenu, Action<CCSPlayerController> action, bool includeBots = true)
    {
        var menu = Api.CreateMenu(prefix + "_select_alive_player", Localizer[menuTitle] + Localizer["MenuTitle.Live"], backMenu: backMenu);

        menu.AddMenuOption("special_targets", Localizer["MenuOption.SpecialTargets"], (_, _) =>
        {
            OpenSelectMultiAliveTargets(caller, prefix, menuTitle, action, includeBots, menu);
        });

        foreach (var player in PlayersUtils.GetOnlinePlayers(includeBots))
        {
            if (!player.IsBot && !Api.CanDoActionWithPlayer(caller.GetSteamId(), player.GetSteamId()))
            {
                continue;
            }

            if (!player.PawnIsAlive) continue;

            menu.AddMenuOption(player.Slot.ToString(), player.PlayerName, (_, _) =>
            {
                action.Invoke(player);
            });
        }

        menu.Open(caller);
    }

    private static void OpenSelectMultiAliveTargets(CCSPlayerController caller, string prefix, string menuTitle, Action<CCSPlayerController> action, bool includeBots, IDynamicMenu? backMenu = null)
    {
        var menu = Api.CreateMenu(prefix + "_select_alive_player", Localizer[menuTitle] + Localizer["MenuTitle.Live"], backMenu: backMenu);

        var players = PlayersUtils.GetOnlinePlayers(includeBots);

        menu.AddMenuOption("me", string.Format(Localizer["MenuOption.Me"].AReplace(["admin"], [caller.PlayerName])), (_, _) =>
        {
            if (!caller.PawnIsAlive)
            {
                caller.Print(Localizer["Error.TargetMustBeAlive"]);
                return;
            }
            action.Invoke(caller);
        });

        menu.AddMenuOption("ct", Localizer["MenuOption.CT"], (_, _) =>
        {
            foreach (var player in players.Where(x => x is { TeamNum: 3, PawnIsAlive: true }))
            {
                action.Invoke(player);
            }
        });

        menu.AddMenuOption("t", Localizer["MenuOption.T"], (_, _) =>
        {
            foreach (var player in players.Where(x => x is { TeamNum: 2, PawnIsAlive: true }))
            {
                action.Invoke(player);
            }
        });

        menu.AddMenuOption("all", Localizer["MenuOption.All"], (_, _) =>
        {
            foreach (var player in players.Where(x => x is { PawnIsAlive: true }))
            {
                action.Invoke(player);
            }
        });

        menu.Open(caller);
    }

    public static void OpenSelectPlayer(CCSPlayerController caller, string idPrefix, string menuTitle, Action<PlayerInfo, IDynamicMenu> action, bool includeBots = false, IDynamicMenu? backMenu = null, string? customTitle = null)
    {
        var menu = Api.CreateMenu(idPrefix + "_select_player", Localizer[menuTitle] + Localizer["MenuTitle.All"], backMenu: backMenu);

        menu.AddMenuOption("special_targets", Localizer["MenuOption.SpecialTargets"], (_, _) =>
        {
            OpenSelectMultiTargets(caller, idPrefix, menuTitle, action, includeBots, menu);
        });

        var players = PlayersUtils.GetOnlinePlayers(includeBots);

        foreach (var player in players)
        {
            if (!player.IsBot && !Api.CanDoActionWithPlayer(caller.GetSteamId(), player.GetSteamId()))
            {
                continue;
            }

            var p = new PlayerInfo(player);

            menu.AddMenuOption(p.SteamId!, p.PlayerName, (_, _) =>
            {
                action.Invoke(p, menu);
            });
        }

        menu.Open(caller);
    }

    private static void OpenSelectMultiTargets(CCSPlayerController caller, string prefix, string menuTitle, Action<PlayerInfo, IDynamicMenu> action, bool includeBots, IDynamicMenu? backMenu = null)
    {
        var menu = Api.CreateMenu(prefix + "_select_alive_player", Localizer[menuTitle] + Localizer["MenuTitle.All"], backMenu: backMenu);

        var players = PlayersUtils.GetOnlinePlayers(includeBots);

        menu.AddMenuOption("me", string.Format(Localizer["MenuOption.Me"].AReplace(["admin"], [caller.PlayerName])), (_, _) =>
        {
            if (!caller.PawnIsAlive)
            {
                caller.Print(Localizer["Error.TargetMustBeAlive"]);
                return;
            }
            action.Invoke(new PlayerInfo(caller), menu);
        });

        menu.AddMenuOption("ct", Localizer["MenuOption.CT"], (_, _) =>
        {
            foreach (var player in players.Where(x => x is { TeamNum: 3 }))
            {
                action.Invoke(new PlayerInfo(player), menu);
            }
        });

        menu.AddMenuOption("t", Localizer["MenuOption.T"], (_, _) =>
        {
            foreach (var player in players.Where(x => x is { TeamNum: 2 }))
            {
                action.Invoke(new PlayerInfo(player), menu);
            }
        });

        menu.AddMenuOption("all", Localizer["MenuOption.All"], (_, _) =>
        {
            foreach (var player in players)
            {
                action.Invoke(new PlayerInfo(player), menu);
            }
        });

        menu.Open(caller);
    }
}