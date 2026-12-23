using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.TestProtocol;

namespace SakuraMod.RuntimeTests;

internal static class SwordRigScenario
{
    public static async Task<Dictionary<string, object?>> ExecuteAsync(
        SakuraTestRequest request, RuntimeAssertionCollector assertions)
    {
        var context = await CombatScenarioContext.StartAsync(request);
        var combat = await context.EnterSwordCombatAsync();
        var enemy = combat.Enemies.Single(c => c.Monster is SwordMonster);
        var sword = (SwordMonster)enemy.Monster!;
        var room = NCombatRoom.Instance!;
        var node = room.GetCreatureNode(enemy)!;
        var sprite = node.Visuals.GetNode<Sprite2D>("%Visuals");
        var rig = sprite.GetNode<Node2D>(FourthActRigActor.ActorNodeName);
        var body = rig.Get("body").As<Sprite2D>();
        string Clip() => rig.Get("clip").AsString();
        Task Recover() => CombatScenarioContext.WaitUntilAsync(() => Clip() == "Idle", "Sword recovery");
        assertions.True("sword_live_rig", FourthActRigActor.Find(node) is not null && sprite.SelfModulate.A == 0);
        assertions.Equal("sword_rest", "Idle", Clip());
        var chain = rig.Get("chain").As<Node2D>();
        string Chains() => string.Join(",", Enumerable.Range(0, 4).Select(band => chain.Call("is_tied", band).AsBool() ? 1 : 0));
        assertions.Equal("sword_bound", "1,1,1,1", Chains());
        assertions.True("sword_chained_to_the_scene", chain.Get("painting").As<Control>() is { Name: var name } && name == "FireTokyoTowerPainting");
        node.SetAnimationTrigger("Hit");
        assertions.Equal("sword_recoil", "Hit", Clip());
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
            assertions.True($"sword_reaches_target_{hits.Count}",
                body.GlobalPosition.DistanceTo(target.VfxSpawnPosition) < rig.GlobalPosition.DistanceTo(target.VfxSpawnPosition));
        }

        var preferences = SaveManager.Instance.PrefsSave;
        var previousSpeed = preferences.FastMode;
        var previousCheck = NonInteractiveMode.AutoSlayerCheck;
        NonInteractiveMode.AutoSlayerCheck = static () => false;
        player.CurrentHpChanged += Observe;
        try
        {
            preferences.FastMode = FastModeType.Normal;
            await CreatureCmd.GainBlock(player, 1, ValueProp.Unpowered, null, false);
            assertions.Equal("sword_feeds", "Charge", Clip());
            assertions.True("sword_edge_lit", sword.StandeeStateGlow > 0);
            assertions.Equal("sword_bursts_one_chain", "0,1,1,1", Chains());
            await CreatureCmd.GainBlock(player, 1, ValueProp.Unpowered, null, false);
            assertions.Equal("sword_bursts_next_chain", "0,0,1,1", Chains());
            foreach (var speed in new[] { FastModeType.Normal, FastModeType.Fast, FastModeType.Instant })
            {
                preferences.FastMode = speed;
                foreach (var id in new[] { "SLASH", "DOUBLE_CUT" })
                {
                    sword.SetMoveImmediate((MoveState)sword.MoveStateMachine!.States[id], forceTransition: true);
                    await sword.PerformMove();
                    await Recover();
                    assertions.Equal($"sword_home_{id}_{speed}", Vector2.Zero, body.Position);
                    assertions.Equal($"sword_spent_{id}_{speed}", 0f, sword.StandeeStateGlow);
                    await CombatScenarioContext.WaitUntilAsync(() => Chains() == "1,1,1,1", "Sword bound again");
                }
            }
            var origin = rig.GlobalPosition;
            await CreatureCmd.Kill(enemy);
            assertions.Equal("sword_falls", "Death", Clip());
            await CombatScenarioContext.WaitUntilAsync(() => !GodotObject.IsInstanceValid(node)
                && !rig.IsProcessing(), "Creature removed and sword at rest");
            assertions.True("sword_remains_in_room", body.IsVisibleInTree()
                && rig.GetParent() == room.BackCombatVfxContainer && origin.IsEqualApprox(rig.GlobalPosition));
            var skeleton = rig.Get("model").As<Node3D>().GetNode<Skeleton3D>("Sword/Skeleton3D");
            var flight = skeleton.GetBoneGlobalPose(skeleton.FindBone("Flight"));
            assertions.True("sword_on_floor", flight.Origin.Y < -4.7f && Mathf.Abs(flight.Basis.Y.X) > 0.98f);
        }
        finally
        {
            player.CurrentHpChanged -= Observe;
            preferences.FastMode = previousSpeed;
            NonInteractiveMode.AutoSlayerCheck = previousCheck;
        }
        const string sequence = "Slash:17,DoubleCut:14,DoubleCut:26";
        assertions.Equal("sword_damage_frames", $"{sequence},{sequence},{sequence}", string.Join(",", hits));
        return new() { ["contacts"] = hits };
    }
}
