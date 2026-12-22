using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class WindyRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterWindyCombatAsync();
        var boss = combat.Enemies.Single(c => c.Monster is WindyMonster);
        var windy = (WindyMonster)boss.Monster!;
        var node = NCombatRoom.Instance!.GetCreatureNode(boss)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        string Clip() => rig.Get("clip").AsString();
        assertions.True("windy_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.True("windy_no_pose_swap", windy.ActionPoseTexture is null &&
            !windy.AssetPaths.Any(path => path.Contains("/wind/action_frames/", StringComparison.Ordinal)));
        assertions.Equal("windy_rest", "Idle", Clip());
        node.SetAnimationTrigger("Hit");
        assertions.Equal("windy_recoil", "Hit", Clip());
        await CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Windy recoil recovery");

        // Observe real HP changes rather than triggering the rig's contacts from the test.
        var player = context.Player.Creature;
        player.SetMaxHpInternal(1000);
        player.SetCurrentHpInternal(1000);
        var hits = new List<string>();
        void Observe(int previous, int current)
        {
            if (current < previous)
                hits.Add($"{Clip()}:{rig.Get("cursor").AsInt32()}");
        }
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Observe;
        try
        {
            foreach (var (id, speed) in new[]
            {
                ("FIRST_GUST", FastModeType.Normal), ("SECOND_GUSTS", FastModeType.Normal),
                ("HEAVY_GALE", FastModeType.Fast), ("SECOND_GUST", FastModeType.Fast),
                ("FIRST_GUSTS", FastModeType.Instant), ("SUMMON_ATTENDANT", FastModeType.Normal)
            })
            {
                preferences.FastMode = speed;
                windy.SetMoveImmediate((MoveState)windy.MoveStateMachine!.States[id], forceTransition: true);
                var move = windy.PerformMove();
                var clip = windy.Presentation(id).RigClip;
                var seen = Clip() == clip;
                while (!move.IsCompleted)
                {
                    seen |= Clip() == clip;
                    await NGame.Instance!.AwaitProcessFrame();
                }
                await move;
                assertions.True($"windy_clip_{id}", seen || Clip() == clip);
                await CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", $"Windy recovery after {id}");
            }
            assertions.Equal("windy_death_duration", windy.DeathAnimLengthOverride, node.StartDeathAnim(false));
            assertions.Equal("windy_death", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !rig.Visible, "Windy feather dispersal");
        }
        finally
        {
            player.CurrentHpChanged -= Observe;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        const string blades = "WindBlades:9,WindBlades:15,WindBlades:21,WindBlades:27,WindBlades:33";
        assertions.Equal("windy_damage_frames", $"Gust:17,{blades},HeavyGale:25,Gust:17,{blades}", string.Join(",", hits));
        assertions.True("windy_called_attendant", combat.Enemies.Any(c => c.Monster is WindAttendantMonster));
        return new() { ["contacts"] = hits };
    }
}
