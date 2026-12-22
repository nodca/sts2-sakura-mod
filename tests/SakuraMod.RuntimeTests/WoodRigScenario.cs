using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Earth;
using SakuraMod.SakuraModCode.FourthAct.Earth.Models;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class WoodRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterWoodCombatAsync();
        var enemy = combat.Enemies.Single(c => c.Monster is WoodMonster);
        var wood = (WoodMonster)enemy.Monster!;
        var node = NCombatRoom.Instance!.GetCreatureNode(enemy)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        string Pose() => $"{Clip()}:{rig.Get("cursor").AsInt32()}";
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Wood recovery");
        assertions.True("wood_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.Equal("wood_rest", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("wood_recoil", "Hit", Clip());
        await Recover();

        var body = (Sprite2D)rig.Get("body").AsGodotObject()!;
        var bar = node.GetNode<NCreatureStateDisplay>("%HealthBar").GetNode<NHealthBar>("%HealthBar").HpBarContainer;
        var portraitScale = body.Texture.GetHeight() * body.GlobalScale.Y / 2400f;
        assertions.True("wood_portrait_scale", Mathf.IsEqualApprox(sprite.GlobalScale.Y, portraitScale));
        // At 0.28 scale the most extended crown and hem reach 259 px from centre
        // across Idle, TwiningStrike, VitalSprout and Hit (alpha > 128).
        var reach = 925f * portraitScale;
        var hemGap = bar.GlobalPosition.Y - (body.GlobalPosition.Y + reach);
        var crownGap = body.GlobalPosition.Y - reach - node.IntentContainer.GetGlobalRect().End.Y;
        assertions.True("wood_health_bar_clear", hemGap >= 0, $"hem gap: {hemGap}");
        assertions.True("wood_intents_clear", crownGap >= 0, $"crown gap: {crownGap}");

        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var events = new List<string>();
        void Damage(int previous, int current)
        {
            if (current < previous)
                events.Add(Pose());
        }
        void Block(int previous, int current)
        {
            if (current > previous)
                events.Add(Pose());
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
                var start = events.Count;
                var strength = enemy.GetPower<StrengthPower>()?.Amount ?? 0;
                var block = enemy.Block;
                foreach (var id in new[] { "TWINING_STRIKE", "VITAL_SPROUT" })
                {
                    wood.SetMoveImmediate((MoveState)wood.MoveStateMachine!.States[id], forceTransition: true);
                    await wood.PerformMove();
                    await Recover();
                }
                assertions.Equal($"wood_contacts_{speed}",
                    "TwiningStrike:19,VitalSprout:33",
                    string.Join(",", events.Skip(start)));
                assertions.Equal($"wood_strength_{speed}", strength + EarthEnemyRules.WoodSproutStrength,
                    enemy.GetPower<StrengthPower>()?.Amount ?? 0);
                assertions.Equal($"wood_block_{speed}", block + EarthEnemyRules.WoodSproutBaseBlock, enemy.Block);
            }
            assertions.Equal("wood_death_duration", 64 / 24f, node.StartDeathAnim(false));
            assertions.Equal("wood_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Wood leaf dispersal");
        }
        finally
        {
            player.CurrentHpChanged -= Damage;
            enemy.BlockChanged -= Block;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return new() { ["contacts"] = events, ["hemGap"] = hemGap, ["crownGap"] = crownGap };
    }
}
