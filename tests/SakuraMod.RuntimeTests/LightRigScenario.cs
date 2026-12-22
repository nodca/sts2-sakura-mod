using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class LightRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterLightCombatAsync();
        var boss = combat.Enemies.Single(c => c.Monster is LightMonster);
        var light = (LightMonster)boss.Monster!;
        var room = NCombatRoom.Instance!;
        var node = room.GetCreatureNode(boss)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Light recovery");
        assertions.True("light_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.Equal("light_rest", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("light_recoil", "Hit", Clip());
        await Recover();

        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        boss.SetCurrentHpInternal(boss.MaxHp / 2);
        var hits = new List<string>();
        void Record()
        {
            var frame = rig.Get("cursor").AsInt32();
            hits.Add($"{Clip()}:{frame}");
            var layer = rig.Get("layer").AsGodotObject() as MeshInstance3D;
            var key = layer?.FindBlendShapeByName($"F{frame:00}") ?? -1;
            assertions.True($"light_exposure_{hits.Count}", layer is { Visible: true }
                && layer.Name == $"FX_{Clip()}" && key >= 0 && layer.GetBlendShapeValue(key) == 1f);
        }
        void Damage(int previous, int current)
        {
            if (current < previous)
                Record();
        }
        void Heal(int previous, int current)
        {
            if (current > previous)
                Record();
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Damage;
        boss.CurrentHpChanged += Heal;
        try
        {
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                var start = hits.Count;
                foreach (var id in new[] { "RADIANCE", "BENEDICTION", "JUDGMENT" })
                {
                    light.SetMoveImmediate((MoveState)light.MoveStateMachine!.States[id], forceTransition: true);
                    await light.PerformMove();
                    await Recover();
                }
                assertions.Equal($"light_contacts_{speed}",
                    "Radiance:17,Benediction:22,BenedictionHeal:19,Judgment:32",
                    string.Join(",", hits.Skip(start)));
            }
            preferences.FastMode = FastModeType.Normal;
            assertions.Equal("light_death_duration", 72 / 24f, node.StartDeathAnim(false));
            assertions.Equal("light_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Light dispersal");
        }
        finally
        {
            player.CurrentHpChanged -= Damage;
            boss.CurrentHpChanged -= Heal;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return new() { ["contacts"] = hits };
    }
}
