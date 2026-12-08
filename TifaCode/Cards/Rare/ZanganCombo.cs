using BaseLib.Extensions;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Tifa.TifaCode.Extensions;

namespace Tifa.TifaCode.Cards.Rare;

public class ZanganCombo() : TifaCard(3, CardType.Attack,
    CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new HitCountVar(4),
        new EnergyVar(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var ownerCreature = Owner?.Creature;

        CenterCardCinematic.Start(RunManager.Instance.NetService.NetId);

        if (ownerCreature != null && Owner?.Character is Character.Tifa tifa)
        {
            AudioHelper.PlayRandomAttack();

            int hitIndex = 0;
            Creature? currentTarget = null;

            tifa.DashTo(
                ownerCreature,
                play.Target,
                durationSeconds: 0.2f,
                distance: 300f,
                overrideAnim: "zangan_combo"
            );

            await Task.Delay(167);

            SfxCmd.Play("res://Tifa/sfx/punch_swing_1.wav");

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .WithHitCount(DynamicVars.HitCount.IntValue)
                .FromCard(this, play)
                .Targeting(play.Target)
                .WithNoAttackerAnim()
                .WithWaitBeforeHit(0.033f, 0.033f)
                .WithHitVfxNode(target =>
                {
                    currentTarget = target;
                    hitIndex++;
                    return null;
                })
                .BeforeDamage(async () =>
                {
                    if (currentTarget == null)
                        return;

                    string vfx = "res://Tifa/scenes/vfx/hit_yellow.tscn";

                    if (hitIndex == 1)
                    {
                        SfxCmd.Play("res://Tifa/sfx/punch_hit_1.wav");
                    }
                    else if (hitIndex == 2)
                    {
                        SfxCmd.Play("res://Tifa/sfx/punch_swing_2.wav");
                        SfxCmd.Play("res://Tifa/sfx/punch_hit_2.wav");
                    }
                    else if (hitIndex == 3)
                    {
                        await Task.Delay(434);

                        AudioHelper.PlayRandomAttackHard();

                        SfxCmd.Play("res://Tifa/sfx/kick_down.wav");
                        SfxCmd.Play("res://Tifa/sfx/kick_hit_1.wav");

                        vfx = "res://Tifa/scenes/vfx/hit_blue.tscn";
                    }
                    else if (hitIndex == 4)
                    {
                        await Task.Delay(200);

                        AudioHelper.PlayRandomLastHit();

                        SfxCmd.Play("res://Tifa/sfx/kick_up.wav");
                        SfxCmd.Play("res://Tifa/sfx/kick_critical_3.wav");
                    }

                    tifa.PlayVfxOnTarget(
                        currentTarget,
                        vfx,
                        "hit"
                    );
                })
                .Execute(choiceContext);

            await Task.Delay(100);
            await tifa.Retreat(ownerCreature, duration: 0.2F);
        }
        else
        {
            await CommonActions.CardAttack(
                this,
                play.Target,
                hitCount: DynamicVars.HitCount.IntValue
            )
            .WithHitFx(null, "res://Tifa/sfx/punch_hit_1.wav")
            .Execute(choiceContext);
        }

        CenterCardCinematic.End(RunManager.Instance.NetService.NetId);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        if (card != this)
        {
            return Task.CompletedTask;
        }

        if (base.IsClone)
        {
            return Task.CompletedTask;
        }

        int amount = CombatManager.Instance.History.CardPlaysFinished
            .Count((CardPlayFinishedEntry e) =>
                e.CardPlay.Card.Type == CardType.Attack &&
                e.CardPlay.Player == base.Owner &&
                e.HappenedThisTurn(base.CombatState));

        ReduceCostBy(amount);

        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != base.Owner)
        {
            return Task.CompletedTask;
        }

        if (cardPlay.Card.Type != CardType.Attack)
        {
            return Task.CompletedTask;
        }

        ReduceCostBy(1);

        return Task.CompletedTask;
    }

    private void ReduceCostBy(int amount)
    {
        base.EnergyCost.AddThisTurn(-amount);
    }
}