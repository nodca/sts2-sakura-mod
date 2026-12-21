using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Earth;
using SakuraMod.SakuraModCode.FourthAct.Earth.Models;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class EarthyRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterEarthyCombatAsync();
        var boss = combat.Enemies.Single(c => c.Monster is EarthyMonster);
        var earthy = (EarthyMonster)boss.Monster!;
        var node = NCombatRoom.Instance!.GetCreatureNode(boss)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        string Pose() => $"{Clip()}:{rig.Get("cursor").AsInt32()}";
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Earthy recovery");
        assertions.True("earthy_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.Equal("earthy_rest", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("earthy_recoil", "Hit", Clip());
        await Recover();

        // Observe the native changes, including the charge after both hits of the same command.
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
            assertions.True($"earthy_effect_{events.Count}",
                layer is { Visible: true } && layer.Name == $"FX_{Clip()}"
                && index >= 0 && layer.GetBlendShapeValue(index) == 1f);
        }

        void Damage(int previous, int current)
        {
            if (current < previous)
                RecordContact("");
        }
        // The first stack fires both PowerApplied and PowerIncreased.
        void Strength(PowerModel power, int change, bool silent)
        {
            if (power is StrengthPower)
                RecordContact("strength@");
        }
        void Block(int previous, int current)
        {
            if (current > previous)
                events.Add($"block@{Clip()}");
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Damage;
        boss.PowerIncreased += Strength;
        boss.BlockChanged += Block;
        try
        {
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                var start = events.Count;
                var strength = boss.GetPower<StrengthPower>()?.Amount ?? 0;
                var block = boss.Block;
                foreach (var id in new[] { "TREMOR", "ROCKFALL", "LANDSLIDE" })
                {
                    earthy.SetMoveImmediate((MoveState)earthy.MoveStateMachine!.States[id], forceTransition: true);
                    await earthy.PerformMove();
                    await Recover();
                }
                assertions.Equal($"earthy_contacts_{speed}",
                    "Tremor:8,Rockfall:12,Rockfall:18,strength@RockfallCharge:10,block@RockfallCharge,Landslide:23",
                    string.Join(",", events.Skip(start)));
                assertions.Equal($"earthy_strength_{speed}", strength + EarthEnemyRules.EarthyChargeStrength,
                    boss.GetPower<StrengthPower>()?.Amount ?? 0);
                assertions.Equal($"earthy_block_{speed}", block + EarthEnemyRules.EarthyChargeBlock, boss.Block);
            }
            assertions.Equal("earthy_death_duration", 64 / 24f, node.StartDeathAnim(false));
            assertions.Equal("earthy_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Earthy amber breakup");
        }
        finally
        {
            player.CurrentHpChanged -= Damage;
            boss.PowerIncreased -= Strength;
            boss.BlockChanged -= Block;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return new() { ["contacts"] = events };
    }
}
