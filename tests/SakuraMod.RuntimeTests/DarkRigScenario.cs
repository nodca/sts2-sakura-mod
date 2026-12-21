using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Dark;
using SakuraMod.SakuraModCode.FourthAct.Dark.Models;
using SakuraMod.SakuraModCode.FourthAct.Dark.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class DarkRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterDarkCombatAsync();
        var boss = combat.Enemies.Single(c => c.Monster is DarkMonster);
        var dark = (DarkMonster)boss.Monster!;
        var node = NCombatRoom.Instance!.GetCreatureNode(boss)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        string Pose() => $"{Clip()}:{rig.Get("cursor").AsInt32()}";
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Dark recovery");
        assertions.True("dark_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.True("dark_no_swap", !sprite.HasNode("FourthActTextureSwapController"));
        assertions.Equal("dark_rest", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("dark_recoil", "Hit", Clip());
        await Recover();

        // Observe the native changes, including the Darkness reset on the stunned turn.
        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var events = new List<string>();
        void RecordContact(string prefix)
        {
            events.Add(prefix + Pose());
            var layer = rig.Get("layer").AsGodotObject() as MeshInstance3D;
            var frame = rig.Get("cursor").AsInt32();
            var index = layer?.FindBlendShapeByName($"F{frame:00}") ?? -1;
            assertions.True($"dark_effect_{events.Count}",
                layer is { Visible: true } && layer.Name == $"FX_{Clip()}"
                && index >= 0 && layer.GetBlendShapeValue(index) == 1f);
        }

        void Damage(int previous, int current)
        {
            if (current < previous)
                RecordContact("");
        }
        void Darkness(PowerModel power, int change, bool silent)
        {
            if (power is DarknessPower && Clip() == "VeilReform")
                RecordContact("reset@");
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Damage;
        boss.PowerIncreased += Darkness;
        try
        {
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                var start = events.Count;
                foreach (var id in new[] { "CONFINEMENT", "NON_CONFINEMENT", "ULTIMATE" })
                {
                    dark.SetMoveImmediate((MoveState)dark.MoveStateMachine!.States[id], forceTransition: true);
                    await dark.PerformMove();
                    await Recover();
                }
                assertions.Equal($"dark_contacts_{speed}", "Envelop:21,Nightfall:17,EternalNight:38",
                    string.Join(",", events.Skip(start)));
                assertions.Equal($"dark_reset_{speed}", DarkEnemyRules.DarknessReset, dark.Darkness);
            }

            preferences.FastMode = FastModeType.Normal;
            await PowerCmd.ModifyAmount(
                new ThrowingPlayerChoiceContext(),
                boss.GetPower<DarknessPower>()!, -1, boss, null, true);
            await dark.BeginTransition();
            await dark.PerformMove();
            await Recover();
            assertions.Equal("dark_transition_contact", "reset@VeilReform:27", events.Last());
            assertions.Equal("dark_transition_reset", DarkEnemyRules.DarknessReset, dark.Darkness);
            assertions.Equal("dark_death_duration", 72 / 24f, node.StartDeathAnim(false));
            assertions.Equal("dark_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Dark star dispersal");
        }
        finally
        {
            player.CurrentHpChanged -= Damage;
            boss.PowerIncreased -= Darkness;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return new() { ["contacts"] = events };
    }
}
