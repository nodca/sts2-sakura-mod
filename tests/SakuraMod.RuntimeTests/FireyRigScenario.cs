using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Fire.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class FireyRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterFireyCombatAsync();
        var boss = combat.Enemies.Single(c => c.Monster is FireyMonster);
        var firey = (FireyMonster)boss.Monster!;
        var room = NCombatRoom.Instance!;
        var node = room.GetCreatureNode(boss)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Firey recovery");
        assertions.True("firey_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.Equal("firey_rest", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("firey_recoil", "Hit", Clip());
        await Recover();

        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var target = room.GetCreatureNode(player)!;
        var hits = new List<string>();
        void Observe(int previous, int current)
        {
            if (current >= previous)
                return;
            hits.Add($"{Clip()}:{rig.Get("cursor").AsInt32()}");
            if (Clip() == "FlameBreath")
                assertions.True($"firey_aim_{hits.Count}",
                    rig.ToGlobal(rig.Get("target").AsVector2()).DistanceTo(target.VfxSpawnPosition) < 1f);
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Observe;
        try
        {
            var blaze = 0;
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                var start = hits.Count;
                foreach (var id in new[] { "ARSON", "FLAME_BREATH", "FIREBALL" })
                {
                    firey.SetMoveImmediate((MoveState)firey.MoveStateMachine!.States[id], forceTransition: true);
                    await firey.PerformMove();
                    if (id == "FLAME_BREATH")
                    {
                        assertions.Equal($"firey_kindle_{speed}", "BreathKindle", Clip());
                        assertions.Equal($"firey_blaze_{speed}", ++blaze, boss.GetPower<FireyBlazePower>()?.Amount ?? 0);
                    }
                    await Recover();
                }
                // Observe HP changes, not simulated contacts. Breath grows by one actual hit per cycle.
                var sustained = string.Concat(Enumerable.Repeat(",FlameBreath:24", blaze));
                assertions.Equal($"firey_damage_frames_{speed}", $"Arson:23,FlameBreath:16{sustained},Fireball:25",
                    string.Join(",", hits.Skip(start)));
            }
            assertions.Equal("firey_death_duration", firey.DeathAnimLengthOverride, node.StartDeathAnim(false));
            assertions.Equal("firey_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Firey ember dispersal");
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
