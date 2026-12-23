using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.Events;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class NothingRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var deadly = request.ScenarioId == SakuraCombatScenarios.NothingRigDeadly;
        var context = await CombatScenarioContext.StartAsync(request,
            ascensionLevel: deadly ? (int)AscensionLevel.DeadlyEnemies : 0);
        var combat = await context.EnterNothingCombatAsync();
        var enemy = combat.Enemies.Single();
        var monster = (ClassicTheNothingMonster)enemy.Monster!;
        assertions.True("nothing_display_name", !string.IsNullOrWhiteSpace(enemy.Name));
        foreach (var move in monster.MoveStateMachine!.States.Values.OfType<MoveState>())
            assertions.True($"nothing_title_{move.StateId}",
                LocString.Exists("monsters", $"{monster.Id.Entry}.moves.{move.StateId}.title"));
        var node = NCombatRoom.Instance!.GetCreatureNode(enemy)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        var body = rig.Get("body").As<Sprite2D>();
        string Clip() => rig.Get("clip").AsString();
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "The Nothing recovery");
        assertions.True("nothing_live_rig", sprite.SelfModulate.A == 0 && body.Texture is ViewportTexture
            && body.Material is ShaderMaterial && body.GlobalPosition.DistanceTo(node.VfxSpawnPosition) < 1f);
        assertions.Equal("nothing_idle", "Idle", Clip());
        await CombatScenarioContext.WaitUntilAsync(() => node.Visuals.HasNode("NothingSphere")
            && rig.Get("cursor").AsSingle() >= 60f, "The Nothing sphere and idle pose");
        var sphere = node.Visuals.GetNode<Node2D>("NothingSphere");
        assertions.True("nothing_sphere_center", sphere.GlobalPosition.DistanceTo(body.GlobalPosition) < 1f);
        node.SetAnimationTrigger("Hit");
        assertions.Equal("nothing_recoil", "Hit", Clip());
        await Recover();

        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var hits = new List<string>();
        var clips = new List<string>();
        var animation = rig.Get("player").As<AnimationPlayer>();
        animation.AnimationStarted += name => clips.Add(name.ToString());
        void Observe(int previous, int current)
        {
            if (current < previous)
                hits.Add($"{Clip()}:{rig.Get("cursor").AsInt32()}");
        }

        async Task Perform(string id, string expected)
        {
            var start = clips.Count;
            monster.SetMoveImmediate((MoveState)monster.MoveStateMachine!.States[id], forceTransition: true);
            await monster.PerformMove();
            assertions.True($"nothing_{id}_{SaveManager.Instance.PrefsSave.FastMode}",
                clips.Skip(start).Contains(expected));
            await Recover();
        }

        // What she closes round the target or herself is there before the move resolves and is let go after.
        async Task PerformHeld(string id, string expected, float closed)
        {
            var heldAt = -1f;
            var held = false;
            void Watch()
            {
                held = rig.Get("sealing").AsBool();
                if (held && heldAt < 0f)
                    heldAt = rig.Get("cursor").AsSingle();
            }
            var frames = rig.GetTree();
            frames.ProcessFrame += Watch;
            try
            {
                await Perform(id, expected);
            }
            finally
            {
                frames.ProcessFrame -= Watch;
            }
            assertions.True($"nothing_{id}_holds_until_resolved", !held && heldAt >= closed);
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Observe;
        try
        {
            preferences.FastMode = FastModeType.Normal;
            var tree = rig.GetTree();
            await PerformHeld("START_VOID", "StartVoid", 24f);
            await Perform("THUMP", "Thump");
            // Her hands stay open while the taken cards fly and close only once the last is in.
            var open = false;
            var closedAt = -1f;
            void WatchHands()
            {
                var taking = rig.Get("taking").AsBool();
                if (open && !taking)
                    closedAt = rig.Get("cursor").AsSingle();
                open = taking;
            }
            tree.ProcessFrame += WatchHands;
            try
            {
                await Perform("DESTRUCTION", "Destruction");
            }
            finally
            {
                tree.ProcessFrame -= WatchHands;
            }
            assertions.True("nothing_hands_wait_for_cards", !open && closedAt is > 17f and < 24f
                && rig.Get("entries").AsGodotArray().Count == (deadly ? 2 : 1));
            assertions.Equal("nothing_single_hits", "Thump:17,Destruction:12", string.Join(",", hits));
            await PerformHeld("WEAKEN", "Weaken", 19f);
            await PerformHeld("STRENGTHEN", "Strengthen", 17f);
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                var start = hits.Count;
                await Perform("BATTER", deadly ? "BatterFour" : "Batter");
                assertions.Equal($"nothing_damage_frames_{speed}",
                    deadly ? "BatterFour:12,BatterFour:18,BatterFour:24,BatterFour:30" : "Batter:12,Batter:18,Batter:24",
                    string.Join(",", hits.Skip(start)));
            }
            preferences.FastMode = FastModeType.Normal;
            var paint = (ShaderMaterial)body.Material;
            // Her sphere is whole until it breaks.
            var whole = 2f;
            void WatchSphere()
            {
                if (GodotObject.IsInstanceValid(rig) && GodotObject.IsInstanceValid(sphere) && Clip() == "Death"
                    && rig.Get("cursor").AsSingle() is > 1f and < 16f)
                    whole = Math.Min(whole, sphere.Modulate.A);
            }
            tree.ProcessFrame += WatchSphere;
            await CreatureCmd.Kill(enemy);
            assertions.True("nothing_death", clips.Contains("Death"));
            await CombatScenarioContext.WaitUntilAsync(() => paint.GetShaderParameter("release").AsSingle() > 0f
                || !GodotObject.IsInstanceValid(rig), "The Nothing veil");
            tree.ProcessFrame -= WatchSphere;
            assertions.True("nothing_sphere_whole_until_it_breaks", whole is > 0.99f and <= 1f);
            assertions.True("nothing_veil_lifts_before_fade", paint.GetShaderParameter("unseal").AsSingle() >= 1f
                && paint.GetShaderParameter("release").AsSingle() > 0f);
            await CombatScenarioContext.WaitUntilAsync(
                () => !GodotObject.IsInstanceValid(rig) || !rig.IsProcessing(), "The Nothing release");
        }
        finally
        {
            player.CurrentHpChanged -= Observe;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        return new() { ["contacts"] = hits, ["clips"] = clips };
    }
}
