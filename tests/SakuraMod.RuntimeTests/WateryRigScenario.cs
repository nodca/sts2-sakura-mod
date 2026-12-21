using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;
using SakuraMod.SakuraModCode.FourthAct.Water.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class WateryRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterWateryCombatAsync();
        var boss = combat.Enemies.Single(c => c.Monster is WateryMonster);
        var watery = (WateryMonster)boss.Monster!;
        var room = NCombatRoom.Instance!;
        var node = room.GetCreatureNode(boss)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Watery recovery");
        assertions.True("watery_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.Equal("watery_rest", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("watery_recoil", "Hit", Clip());
        await Recover();

        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var reservoir = boss.GetPower<WaterReservoirPower>()!;
        var hits = new List<string>();
        void Observe(int previous, int current)
        {
            if (current < previous)
                hits.Add($"{Clip()}:{rig.Get("cursor").AsInt32()}");
        }

        async Task Play(string id)
        {
            watery.SetMoveImmediate((MoveState)watery.MoveStateMachine!.States[id], forceTransition: true);
            await watery.PerformMove();
            await Recover();
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Observe;
        try
        {
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                var start = hits.Count;
                await Play("TIDAL_DRAW");
                await Play("WATER_DRAGON");
                reservoir.Add(player, 8);
                await Play("WATER_DRAGON");
                assertions.Equal($"watery_consumed_{speed}", 0, reservoir.For(player));
                await Play("FLOOD");
                assertions.Equal($"watery_damage_frames_{speed}",
                    "TidalDraw:11,WaterDragon:24,WaterDragon:24,DragonEcho:13,Flood:12",
                    string.Join(",", hits.Skip(start)));
            }
            assertions.Equal("watery_death_duration", watery.DeathAnimLengthOverride, node.StartDeathAnim(false));
            assertions.Equal("watery_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Watery dissolve");
        }
        finally
        {
            player.CurrentHpChanged -= Observe;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return new() { ["contacts"] = hits };
    }
}
