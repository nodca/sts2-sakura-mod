using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;
using SakuraMod.SakuraModCode.FourthAct.Water.Powers;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class RainRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterRainCombatAsync();
        var enemy = combat.Enemies.Single(c => c.Monster is RainMonster);
        var rain = (RainMonster)enemy.Monster!;
        var node = NCombatRoom.Instance!.GetCreatureNode(enemy)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        string Pose() => $"{Clip()}:{rig.Get("cursor").AsInt32()}";
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Rain recovery");

        assertions.True("rain_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.Equal("rain_rest", "Idle", Clip());
        var body = (Sprite2D)rig.Get("body").AsGodotObject()!;
        var bar = node.GetNode<NCreatureStateDisplay>("%HealthBar").GetNode<NHealthBar>("%HealthBar").HpBarContainer;
        var pixelScale = body.Texture.GetHeight() * body.GlobalScale.Y / 2400f;
        assertions.True("rain_portrait_scale", Mathf.IsEqualApprox(sprite.GlobalScale.Y, pixelScale));
        // Flood has the widest vertical excursion: wing tips at 17, tail at 28.
        rig.Call("begin", "Flood");
        rig.Call("pose", 17f);
        var wingGap = body.GlobalPosition.Y - 977f * pixelScale - node.IntentContainer.GetGlobalRect().End.Y;
        rig.Call("pose", 28f);
        var gap = bar.GlobalPosition.Y - (body.GlobalPosition.Y + 1053f * pixelScale);
        rig.Call("begin", "Idle");
        assertions.True("rain_tail_clear", gap >= 0, $"tail gap: {gap}");
        assertions.True("rain_intent_clear", wingGap >= 0, $"wing gap: {wingGap}");
        node.SetAnimationTrigger("Hit");
        assertions.Equal("rain_recoil", "Hit", Clip());
        await Recover();

        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var contacts = new List<string>();
        void Damage(int previous, int current)
        {
            if (current < previous)
                contacts.Add(Pose());
        }
        void Block(int previous, int current)
        {
            if (current > previous)
                contacts.Add(Pose());
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Damage;
        enemy.BlockChanged += Block;
        try
        {
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                var start = contacts.Count;
                foreach (var id in new[] { "DOWNPOUR", "CLOUD_COVER", "FLOOD" })
                {
                    rain.SetMoveImmediate((MoveState)rain.MoveStateMachine!.States[id], forceTransition: true);
                    await rain.PerformMove();
                    await Recover();
                }
                assertions.Equal($"rain_contacts_{speed}", "Downpour:19,CloudCover:17,Flood:24",
                    string.Join(",", contacts.Skip(start)));
                assertions.True($"rain_drenched_{speed}", player.GetPower<DrenchedPower>() is not null);
            }
            assertions.Equal("rain_death_duration", 60 / 24f, node.StartDeathAnim(false));
            assertions.Equal("rain_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Rain dispersal");
        }
        finally
        {
            player.CurrentHpChanged -= Damage;
            enemy.BlockChanged -= Block;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return new() { ["contacts"] = contacts, ["tailGap"] = gap, ["wingGap"] = wingGap };
    }
}
