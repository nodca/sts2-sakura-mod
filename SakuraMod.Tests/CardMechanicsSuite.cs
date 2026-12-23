using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Relics;
using SakuraMod.SakuraModCode;

public sealed class CardMechanicsSuite
{
    [Fact]
    public void ElementSpellAddedEffectsExposeTheirMechanicTips()
    {
        Assert.Contains(SakuraKeywords.Frostbite, SakuraCardHoverTips.KeywordTips(new SpellShuiLong()));
        Assert.DoesNotContain(SakuraKeywords.Stabilize, SakuraCardHoverTips.KeywordTips(new SpellLeiDi()));
        Assert.DoesNotContain(SakuraKeywords.Stabilize, SakuraCardHoverTips.KeywordTips(new SpellFengHua()));
    }

    [Fact]
    public void SynchronizedPairsAreIndependentAcrossTemplateAndCardClones()
    {
        var template = new SynchronizedCardPairModifier();
        var first = (SynchronizedCardPairModifier)template.MutableClone();
        var second = (SynchronizedCardPairModifier)template.MutableClone();
        var pairsField = typeof(SynchronizedCardPairModifier).GetField("_pairedCards",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var firstPairs = (List<CardModel>)pairsField.GetValue(first)!;
        var secondPairs = (List<CardModel>)pairsField.GetValue(second)!;
        var pairedCard = new Choice();
        firstPairs.Add(pairedCard);

        Assert.Empty(secondPairs);
        Assert.Empty((List<CardModel>)pairsField.GetValue(template)!);

        var copy = (SynchronizedCardPairModifier)first.MutableClone();
        var copiedPairs = (List<CardModel>)pairsField.GetValue(copy)!;
        Assert.Equal(new[] { pairedCard }, copiedPairs);
        copiedPairs.Clear();
        Assert.Equal(new[] { pairedCard }, firstPairs);
    }

    [Theory]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 2)]
    [InlineData(2, 5, 2)]
    [InlineData(2, 6, 4)]
    [InlineData(3, 2, 0)]
    [InlineData(3, 5, 3)]
    [InlineData(3, 6, 6)]
    public void ClowIllusionPaysOnlyForFullSetsOfThreeExhaustedCards(int magic, int exhaustedCards, int bonus) =>
        Assert.Equal(bonus, ClowIllusion.ExhaustBonus(magic, exhaustedCards));

    [Fact]
    public void BubblesPreviewFiltersAndDeduplicatesWithoutReadingNonCombatTargets()
    {
        var amountField = typeof(PowerModel).GetField("_amount",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var strength = new StrengthPower();
        var buffer = new BufferPower();
        var powers = new PowerModel[] { strength, new StrengthPower(), new SandpitPower(), buffer, new DexterityPower() };
        foreach (var power in powers)
            amountField.SetValue(power, power is DexterityPower ? -2 : 2);

        Assert.Equal(new PowerModel[] { strength, buffer }, BubblesPreview.Buffs(new SakuraBubbles(), powers));
        Assert.Equal(new PowerModel[] { strength }, BubblesPreview.Buffs(new ClowBubbles(), powers));
        Assert.Empty(BubblesPreview.Buffs(new SakuraBubbles(), [powers[2], powers[4]]));
        Assert.Equal("SAKURAMOD-BUBBLES.previewNone",
            new ClowBubbles().PreviewDescription(null)?.LocEntryKey);
        Assert.Equal("SAKURAMOD-BUBBLES.previewNone",
            new SakuraBubbles().PreviewDescription(null)?.LocEntryKey);
        Assert.Null(new ClowJump().PreviewDescription(null));
    }

    [Fact]
    public void BubblesDispelIncludesIndependentBuffsButProtectsEncounterState()
    {
        var amountField = typeof(PowerModel).GetField("_amount",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var candidates = new PowerModel[]
        {
            new StrengthPower(), new HighVoltagePower(), new BufferPower(), new PersonalHivePower(),
            new SandpitPower(), new SwipePower(), new HeistPower(), new PossessStrengthPower(),
            new MinionPower(), new AdaptablePower(), new FlutterPower(), new RavenousPower(),
            new SkittishPower(), new PainfulStabsPower(), new HardenedShellPower(), new WeakPower(),
            new ClassicMagicChargePower()
        };
        foreach (var power in candidates)
            amountField.SetValue(power, 2);

        Assert.Equal(candidates.Take(4), candidates.Where(SakuraPowerRules.IsBubblesRemovableBuff));
        foreach (var power in new PowerModel[] { new StrengthPower(), new DexterityPower() })
        {
            foreach (var amount in new[] { -2, 0, 2 })
            {
                amountField.SetValue(power, amount);
                Assert.Equal(amount > 0, SakuraPowerRules.IsBubblesRemovableBuff(power));
            }
        }

        Assert.Equal(candidates.Take(1), candidates.Where(SakuraPowerRules.IsBubblesBasicBuff));
        var ritual = new RitualPower();
        var intangible = new IntangiblePower();
        amountField.SetValue(ritual, 2);
        amountField.SetValue(intangible, 2);
        Assert.True(SakuraPowerRules.IsBubblesBasicBuff(ritual));
        Assert.False(SakuraPowerRules.IsBubblesBasicBuff(intangible));
        Assert.True(SakuraPowerRules.IsBubblesRemovableBuff(intangible));
        Assert.Contains(SakuraCardHoverTips.BubblesBasicBuffTipKey, SakuraCardHoverTips.StaticTipKeys(new ClowBubbles()));
        Assert.DoesNotContain(SakuraCardHoverTips.BubblesBuffTipKey, SakuraCardHoverTips.StaticTipKeys(new ClowBubbles()));
        Assert.Contains(SakuraCardHoverTips.BubblesBuffTipKey, SakuraCardHoverTips.StaticTipKeys(new SakuraBubbles()));
    }

    [Fact]
    public void CleansingUsesExplicitNativeWhitelistAndSharedHoverTips()
    {
        foreach (var power in new PowerModel[] { new WeakPower(), new VulnerablePower(), new FrailPower(), new PoisonPower() })
            Assert.True(SakuraActions.IsCleansableDebuff(power));
        foreach (var power in new PowerModel[] { new TenderPower(), new ChainsOfBindingPower(), new ClassicMagicChargePower() })
            Assert.False(SakuraActions.IsCleansableDebuff(power));
        Assert.Contains(SakuraCardHoverTips.DebuffTipKey, SakuraCardHoverTips.StaticTipKeys(new ClowJump()));
        Assert.Contains(SakuraCardHoverTips.DebuffTipKey, SakuraCardHoverTips.StaticTipKeys(new SakuraJump()));
        Assert.Contains(SakuraCardHoverTips.ReleaseTipKey, SakuraCardHoverTips.StaticTipKeys(new SpellRelease()));
        Assert.DoesNotContain(SakuraCardHoverTips.DebuffTipKey, SakuraCardHoverTips.StaticTipKeys(new Blank()));
    }

    [Fact]
    public void SpellTurnLeavesCombatInsteadOfDiscardWhenPlayed()
    {
        RegressionTestHarness.Require(
            !new SpellTurn().Keywords.Contains(CardKeyword.Exhaust)
            && !new SpellTurn().CanonicalKeywords.Contains(CardKeyword.Retain)
            && !new SpellTurn().Keywords.Contains(CardKeyword.Retain),
            "Expected Spell Turn to no longer advertise Exhaust or Retain.");
        RegressionTestHarness.Require(
            SakuraCardHoverTips.KeywordTips(new SpellTurn()).Contains(SakuraKeywords.Purge),
            "Expected Spell Turn to source its Purge hover tip from the card text capability.");
        RegressionTestHarness.Require(
            SpellTurn.ResultPileFor(PileType.Discard) == PileType.None
            && SpellTurn.ResultPileFor(PileType.Exhaust) == PileType.Exhaust,
            "Expected a played Spell Turn to leave the combat while still respecting forced exhaust.");

        var deckTurn = RegressionTestHarness.MutableForCostTest(new SpellTurn());
        var handTurn = RegressionTestHarness.MutableForCostTest(new SpellTurn());
        SpellTurn.ApplyGrantedHandTurnKeywords(handTurn);
        RegressionTestHarness.Require(
            !deckTurn.Keywords.Contains(CardKeyword.Retain)
            && handTurn.Keywords.Contains(CardKeyword.Retain),
            "Expected granted combat hand Turn copy to gain Retain while leaving the deck body without Retain.");
    }

    [Fact]
    public void ClearCardEffectsExcludeTurnButKeepOtherSpellCardsEligible()
    {
        RegressionTestHarness.Require(
            !SakuraSourceCardRules.CanBeTargetedByClearCardEffects(new SpellTurn())
            && SakuraSourceCardRules.CanBeTargetedByClearCardEffects(new SpellRelease())
            && SakuraSourceCardRules.CanBeTargetedByClearCardEffects(new SpellEmptySpell()),
            "Expected Clear Card effects to exclude Turn while leaving non-conversion Spell cards eligible.");
    }

    [Fact]
    public void ClassicWateryDetectionCountsAcrossFamilies()
    {
        var clowCloud = new ClowCloud();
        var hand = new List<CardModel>
        {
            clowCloud,
            new ClowWatery(),
            new SakuraWatery(),
            new Reflect(),
            new Gale()
        };
        RegressionTestHarness.Require(
            hand.Count(card => SakuraActions.HasElement(card, SakuraElement.Water)) == 4,
            "Expected Watery detection to cover Clow, Sakura and Clear cards while excluding other elements.");

        RegressionTestHarness.Require(
            SakuraArrow.CountDistinctCardTypes([
                new ClowSword(),
                new ClowSword(),
                new SakuraSword(),
                new Reflect(),
                new Reflect(),
                new SpellShuiLong(),
                new MegaCrit.Sts2.Core.Models.Cards.Clumsy(),
                new MegaCrit.Sts2.Core.Models.Cards.Clumsy()
            ]) == 5,
            "Expected Sakura Arrow to count each distinct discarded card type once across mod and vanilla card families.");

        RegressionTestHarness.Require(
            SakuraSnowRules.CountsAsWateryCard(new ClowWatery())
            && SakuraSnowRules.CountsAsWateryCard(new SakuraWatery())
            && SakuraSnowRules.CountsAsWateryCard(new Reflect())
            && SakuraSnowRules.CountsAsWateryCard(new SpellShuiLong())
            && !SakuraSnowRules.CountsAsWateryCard(new Gale()),
            "Expected Snow rules to count every Watery card across families.");
    }

    [Fact]
    public void SpellReleaseTargetsAllThreeSourceCardEras()
    {
        RegressionTestHarness.Require(
            SpellRelease.CanRelease(new ClowSword())
            && SpellRelease.CanRelease(new SakuraSword())
            && SpellRelease.CanRelease(new Gale())
            && !SpellRelease.CanRelease(new SpellSeal())
            && !SpellRelease.CanRelease(new MegaCrit.Sts2.Core.Models.Cards.Clumsy()),
            "Expected Release to target Clow, Sakura, and Clear Cards without broadening to Spell or vanilla cards.");
    }

    [Fact]
    public void SwordJadeReleaseDoublesAppearSpellCount()
    {
        foreach (var upgraded in new[] { false, true })
        {
            var appear = RegressionTestHarness.MutableForCostTest(new Appear());
            if (upgraded)
                appear.UpgradeInternal();

            Assert.True(appear.DynamicVars.TryGetValue("Cards", out var count));
            var baseCount = count.IntValue;
            SakuraReleaseState.Apply(appear, ClassicSwordJadeRelic.ReleaseRate);
            Assert.Equal(baseCount * 2, count.IntValue);
            SakuraReleaseState.Reset(appear);
            Assert.Equal(baseCount, count.IntValue);
        }
    }

    [Fact]
    public async Task SpellReleaseScalesAndResetsTransparentCardValues()
    {
        var gale = RegressionTestHarness.MutableForCostTest(new Gale());
        var reflect = RegressionTestHarness.MutableForCostTest(new Reflect());
        var baseDamage = gale.DynamicVars.Damage.IntValue;
        var baseCards = gale.DynamicVars["Cards"].IntValue;
        var baseBlock = reflect.DynamicVars.Block.IntValue;

        SakuraReleaseState.Apply(gale, 0.5f);
        SakuraReleaseState.Apply(reflect, 0.5f);

        Assert.Equal(baseDamage + (int)Math.Floor(baseDamage * 0.5f), gale.DynamicVars.Damage.IntValue);
        Assert.Equal(baseCards + (int)Math.Floor(baseCards * 0.5f), gale.DynamicVars["Cards"].IntValue);
        Assert.Equal(baseBlock + (int)Math.Floor(baseBlock * 0.5f), reflect.DynamicVars.Block.IntValue);
        Assert.True(gale.Keywords.Contains(CardKeyword.Exhaust));
        Assert.True(gale.Keywords.Contains(CardKeyword.Ethereal));

        await gale.AfterCardExhausted(null!, gale, causedByEthereal: true);
        Assert.False(SpellRelease.CanRelease(gale));
        SakuraReleaseState.Apply(gale, 0.5f);
        Assert.Equal(baseDamage + (int)Math.Floor(baseDamage * 0.5f), gale.DynamicVars.Damage.IntValue);

        SakuraReleaseState.Reset(gale);
        SakuraReleaseState.Reset(reflect);
        Assert.Equal(baseDamage, gale.DynamicVars.Damage.IntValue);
        Assert.Equal(baseCards, gale.DynamicVars["Cards"].IntValue);
        Assert.Equal(baseBlock, reflect.DynamicVars.Block.IntValue);
        Assert.False(gale.Keywords.Contains(CardKeyword.Exhaust));
        Assert.False(gale.Keywords.Contains(CardKeyword.Ethereal));
    }

    [Fact]
    public void GravitationReturnsKeepThePlayedLocalCostUntilEndOfTurn()
    {
        var discounted = RegressionTestHarness.MutableForCostTest(new Transfer());
        var canonical = discounted.EnergyCost.Canonical;
        discounted.EnergyCost.SetThisTurnOrUntilPlayed(0, true);
        GravitationHoldPower.PreservePlayedLocalCost(discounted, discounted.EnergyCost.GetWithModifiers(CostModifiers.Local));
        discounted.EnergyCost.AfterCardPlayedCleanup();
        var localCost = discounted.EnergyCost.GetWithModifiers(CostModifiers.Local);

        Assert.Equal(0, localCost);
        Assert.True(GravitationHoldPower.TryIncreaseReturnedCardCost(discounted, 1, localCost, out var returnedCost));
        Assert.Equal(1, returnedCost);
        discounted.EnergyCost.EndOfTurnCleanup();
        Assert.Equal(canonical, discounted.EnergyCost.GetWithModifiers(CostModifiers.Local));

        var undiscounted = RegressionTestHarness.MutableForCostTest(new Transfer());
        GravitationHoldPower.PreservePlayedLocalCost(undiscounted, undiscounted.EnergyCost.GetWithModifiers(CostModifiers.Local));
        undiscounted.EnergyCost.AfterCardPlayedCleanup();
        Assert.Equal(canonical, undiscounted.EnergyCost.GetWithModifiers(CostModifiers.Local));
        undiscounted.EnergyCost.UpgradeBy(-1);
        Assert.Equal(canonical - 1, undiscounted.EnergyCost.GetWithModifiers(CostModifiers.Local));
    }

    [Fact]
    public void ReleaseTracksIndividualCardsAndCopiesWithoutStacking()
    {
        var first = RegressionTestHarness.MutableForCostTest(new Gale());
        var second = RegressionTestHarness.MutableForCostTest(new Gale());
        var baseDamage = first.DynamicVars.Damage.IntValue;
        first.EnergyCost.SetThisTurnOrUntilPlayed(0, true);
        SakuraReleaseState.Apply(first, 0.5f);

        Assert.False(SpellRelease.CanRelease(first));
        Assert.True(SpellRelease.CanRelease(second));
        first.EnergyCost.AfterCardPlayedCleanup();
        Assert.Equal(0, first.EnergyCost.GetWithModifiers(CostModifiers.Local));
        first.EnergyCost.EndOfTurnCleanup();
        Assert.Equal(first.EnergyCost.Canonical, first.EnergyCost.GetWithModifiers(CostModifiers.Local));
        SakuraReleaseState.Apply(second, 0.5f);
        Assert.Equal(first.DynamicVars.Damage.IntValue, second.DynamicVars.Damage.IntValue);

        var copy = RegressionTestHarness.MutableForCostTest(new Gale());
        foreach (var (name, variable) in first.DynamicVars)
            copy.DynamicVars[name].BaseValue = variable.BaseValue;
        SakuraReleaseState.CopyState(first, copy);
        SakuraReleaseState.Apply(copy, 0.5f);
        Assert.Equal(first.DynamicVars.Damage.IntValue, copy.DynamicVars.Damage.IntValue);
        Assert.False(SpellRelease.CanRelease(copy));

        SakuraReleaseState.Reset(copy);
        Assert.Equal(baseDamage, copy.DynamicVars.Damage.IntValue);
        Assert.True(SpellRelease.CanRelease(copy));
        Assert.False(SpellRelease.CanRelease(first));
    }

    [Fact]
    public void SpellReleaseUsesOneValuePathAndPreservesAdjustedValueOrdering()
    {
        var clowSword = RegressionTestHarness.MutableForCostTest(new ClowSword());
        var baseDamage = clowSword.DynamicVars.Damage.IntValue;

        SakuraReleaseState.Apply(clowSword, 0.5f);

        var adjustedBase = (int)Math.Floor(baseDamage * 1.6m);
        RegressionTestHarness.Require(
            clowSword.DynamicVars.Damage.IntValue == baseDamage + (int)Math.Floor(baseDamage * 0.5f)
            && SakuraSourceCardValues.EffectiveValue(clowSword, clowSword.DynamicVars.Damage)
                == clowSword.DynamicVars.Damage.IntValue
            && SakuraReleaseState.AdjustedReleasedValue(
                clowSword,
                clowSword.DynamicVars.Damage.Name,
                clowSword.DynamicVars.Damage.IntValue,
                value => (int)Math.Floor(value * 1.6m)) == adjustedBase + (int)Math.Floor(adjustedBase * 0.5f),
            "Expected every source era to use direct Release scaling while preserving adjustment-before-Release ordering.");

        SakuraReleaseState.Reset(clowSword);
    }

    [Fact]
    public void ClowMirrorSakuraMappingsUseCanonicalTargetValues()
    {
        static CardModel CreateCanonical(Type type) =>
            (CardModel)(Activator.CreateInstance(type)
                ?? throw new InvalidOperationException($"Could not create {type.Name}."));

        var sakuraSword = new SakuraSword();
        var canonicalClowSword = new ClowSword();
        var mappedSword = SakuraSourceCardRules.CreateMirrorCopySource(
            sakuraSword,
            static _ => true,
            CreateCanonical,
            static _ => throw new InvalidOperationException("Sakura mappings must not clone their source."));

        RegressionTestHarness.Require(
            mappedSword is ClowSword
            && mappedSword.DynamicVars.Damage.IntValue == canonicalClowSword.DynamicVars.Damage.IntValue
            && mappedSword.EnergyCost.Canonical == canonicalClowSword.EnergyCost.Canonical,
            "Expected Mirror to map Sakura Sword to a canonical Clow Sword without mutating the source.");

        var clowSword = new ClowSword();
        var expectedClone = new ClowSword();
        var clonedSword = SakuraSourceCardRules.CreateMirrorCopySource(
            clowSword,
            static _ => false,
            static _ => throw new InvalidOperationException("Same-model Mirror copies must not use the cross-model factory."),
            source => ReferenceEquals(source, clowSword)
                ? expectedClone
                : throw new InvalidOperationException("Mirror cloned the wrong source card."));
        RegressionTestHarness.Require(
            ReferenceEquals(clonedSword, expectedClone),
            "Expected Mirror to keep using the source clone path for a selected Clow Card.");

        RegressionTestHarness.Require(
            SakuraSourceCardRules.CreateMirrorCopySource(
                new SakuraLove(),
                static _ => false,
                CreateCanonical,
                static _ => throw new InvalidOperationException("Love mapping must not clone its source.")) is SpellEmptySpell
            && SakuraSourceCardRules.CreateMirrorCopySource(
                new SakuraHope(),
                static _ => false,
                CreateCanonical,
                static _ => throw new InvalidOperationException("Hope mapping must not clone its source.")) is ClowNothing,
            "Expected Mirror's Love and Hope mappings to remain canonical Empty Spell and Clow Nothing cards.");
    }

    [Fact]
    public void ElementSetReflectionAndDreamFreeLifecycleRemainStable()
    {
        RegressionTestHarness.Require(
            (SakuraElementSet.Wind | SakuraElementSet.Fire).HasElement(SakuraElement.Wind)
            && (SakuraElementSet.Wind | SakuraElementSet.Fire).HasElement(SakuraElement.Fire),
            "Expected Sakura element sets to retain each declared element identity.");

        Assert.Equal(8, ReflectionPower.ReflectedDamage(17, 1));
        Assert.Equal(17, ReflectionPower.ReflectedDamage(17, 2));
        Assert.Equal(25, ReflectionPower.ReflectedDamage(17, 3));
        Assert.Equal(5, ReflectionPower.ReflectedDamage(10, 1));
        Assert.Equal(10, ReflectionPower.ReflectedDamage(10, 2));
        Assert.Equal(15, ReflectionPower.ReflectedDamage(10, 3));

        var dreamGeneratedThrough = RegressionTestHarness.MutableForCostTest(new ClowThrough());
        SakuraMagicCharge.SetFreeForRestOfTurn(dreamGeneratedThrough);
        RegressionTestHarness.Require(
            dreamGeneratedThrough.EnergyCost.GetWithModifiers(CostModifiers.Local) == 0
            && !dreamGeneratedThrough.EnergyCost.AfterCardPlayedCleanup()
            && dreamGeneratedThrough.EnergyCost.GetWithModifiers(CostModifiers.Local) == 0
            && dreamGeneratedThrough.EnergyCost.EndOfTurnCleanup()
            && dreamGeneratedThrough.EnergyCost.GetWithModifiers(CostModifiers.Local) == dreamGeneratedThrough.EnergyCost.Canonical,
            "Expected Dream-generated free cost to persist through play until end-of-turn cleanup.");
    }

    [Fact]
    public void ClassicAndClearHoverTextContractsRemainStable()
    {
        RegressionTestHarness.Require(
            SakuraCardHoverTips.Plan(new ClowSword()).Cards.SequenceEqual([typeof(SakuraSword)]),
            "Expected Clow hover tips to preview the matching Sakura counterpart.");

        var generatedSpells = new (CardModel Card, Type Spell)[]
        {
            (new ClowEarthy(), typeof(SpellLeiDi)), (new SakuraEarthy(), typeof(SpellLeiDi)),
            (new ClowFirey(), typeof(SpellHuoShen)), (new SakuraFirey(), typeof(SpellHuoShen)),
            (new ClowWatery(), typeof(SpellShuiLong)), (new SakuraWatery(), typeof(SpellShuiLong)),
            (new ClowWindy(), typeof(SpellFengHua)), (new SakuraWindy(), typeof(SpellFengHua)),
            (new ClowMove(), typeof(SpellEmptySpell)), (new SakuraMove(), typeof(SpellEmptySpell))
        };
        foreach (var (card, spell) in generatedSpells)
        {
            RegressionTestHarness.Require(
                SakuraCardHoverTips.Plan(card).Cards.Contains(spell),
                $"Expected {card.GetType().Name} to preview its generated {spell.Name}.");
        }
    }

    [Fact]
    public void SakuraCardsDeclareOnlyCardAndPowerModelReferences()
    {
        foreach (var type in SakuraContentRegistration.AllCardTypesForRegistration()
                     .Where(static type => typeof(SakuraCardModel).IsAssignableFrom(type)))
        {
            var card = (SakuraCardModel)Activator.CreateInstance(type)!;
            RegressionTestHarness.Require(
                card.ReferencedCardTypes.All(typeof(CardModel).IsAssignableFrom)
                && card.ReferencedPowerTypes.All(typeof(PowerModel).IsAssignableFrom),
                $"Expected {type.Name} to reference only card and power model types.");
        }
    }

    [Fact]
    public void SakuraCardsAddTheirVoidAndClowTipsOnTopOfDeclarations()
    {
        var voidType = typeof(MegaCrit.Sts2.Core.Models.Cards.Void);
        RegressionTestHarness.Require(
            SakuraCardHoverTips.Plan(new SakuraSword()).Cards.Contains(voidType)
            && SakuraCardHoverTips.Plan(new SakuraSword()).Keywords.Contains(SakuraKeywords.SakuraCard),
            "Expected Sakura Cards that add Void to preview Void and explain Sakura Card.");
        RegressionTestHarness.Require(
            SakuraCardHoverTips.Plan(new ClowShadow()).Powers.SequenceEqual([typeof(BlurPower)])
            && SakuraCardHoverTips.Plan(new ClowShadow()).StaticKeys.Contains("SAKURAMOD-EARTHY_CARD"),
            "Expected a Clow Card's declared power tip to sit beside its element rule tip.");
        RegressionTestHarness.Require(
            SakuraCardHoverTips.Plan(new ClowSnow()).DependentPowers.SequenceEqual([typeof(ClassicFreezePower)]),
            "Expected Frostbite to bring its Freeze power tip.");
    }

    [Fact]
    public void SakuraLightAndLibraCoreCalculationsRemainValid()
    {
        RegressionTestHarness.Require(
            ClassicLightSakuraPower.IsStatusOrCurse(CardType.Status)
            && ClassicLightSakuraPower.IsStatusOrCurse(CardType.Curse)
            && !ClassicLightSakuraPower.IsStatusOrCurse(CardType.Skill)
            && RegressionTestHarness.DeclaresMethod<ClassicLightSakuraPower>("TryModifyKeywordsInCombat")
            && RegressionTestHarness.DeclaresMethod<ClassicLightSakuraPower>("ModifyCardPlayResultLocation")
            && RegressionTestHarness.DeclaresMethod<ClassicLightSakuraPower>("AfterCardPlayed")
            && !RegressionTestHarness.DeclaresMethod<ClassicLightSakuraPower>("TryModifyEnergyCostInCombat"),
            "Expected Sakura Light to make Status and Curse cards playable and Exhausting without changing their costs.");

        RegressionTestHarness.Require(
            SakuraLibra.EnergyFromCharge(-1) == 0
            && SakuraLibra.EnergyFromCharge(0) == 0
            && SakuraLibra.EnergyFromCharge(2) == 0
            && SakuraLibra.EnergyFromCharge(3) == 1
            && SakuraLibra.EnergyFromCharge(8) == 2
            && SakuraLibra.EnergyFromCharge(9) == 3,
            "Expected Sakura Libra to convert every 3 Magic Charge into 1 Energy.");
    }

    [Fact]
    public void CardDamageHelpersRequireCardPlayContext()
    {
        var sourceAttackMethods = typeof(SakuraCardModel)
            .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(static method => method.Name is "DealDamage" or "DealDamageToEnemies" or "DealDamageToRandomEnemies" or "DealDamageHit")
            .ToList();
        static bool DeclaresResultPileMethod(Type type) => type.GetMethod(
            "GetResultLocationForCardPlay",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly) is not null;

        RegressionTestHarness.Require(
            sourceAttackMethods.Count == 5
            && sourceAttackMethods.All(static method => method.GetParameters().Any(static parameter => parameter.ParameterType == typeof(CardPlay)))
            && !DeclaresResultPileMethod(typeof(Transfer))
            && DeclaresResultPileMethod(typeof(ClowRain))
            && !DeclaresResultPileMethod(typeof(ClowTime))
            && DeclaresResultPileMethod(typeof(ClowFlower))
            && DeclaresResultPileMethod(typeof(SakuraFlower)),
            "Expected shared card-damage helpers to require CardPlay and result-location overrides to belong to the intended cards.");
    }

    [Fact]
    public void ActionChoiceExchangeAndManifestPoolContractsHold()
    {
        var action = RegressionTestHarness.MutableForCostTest(new global::SakuraMod.SakuraModCode.Cards.Action());
        var baseCost = action.EnergyCost.GetWithModifiers(CostModifiers.Local);
        action.UpgradeInternal();
        var upgradedCost = action.EnergyCost.GetWithModifiers(CostModifiers.Local);
        RegressionTestHarness.Require(
            baseCost == 1
            && upgradedCost == 1
            && action.DynamicVars["ExtraDraw"].IntValue == 2,
            "Expected Action to keep cost 1 after upgrade and draw 2 on Extra Effect.");

        var guardChoice = RegressionTestHarness.MutableForCostTest(new ChoiceRemindChoice());
        var strikeChoice = RegressionTestHarness.MutableForCostTest(new ChoiceManifestChoice());
        RegressionTestHarness.Require(
            guardChoice.DynamicVars.Block.IntValue == 8
            && guardChoice.DynamicVars["RemindCards"].IntValue == 1
            && strikeChoice.DynamicVars.Damage.IntValue == 10
            && strikeChoice.DynamicVars["ManifestCards"].IntValue == 1,
            "Expected Choice Guard to pair Block with Remind and Strike to pair Damage with Manifest.");

        guardChoice.UpgradeInternal();
        strikeChoice.UpgradeInternal();
        RegressionTestHarness.Require(
            guardChoice.DynamicVars.Block.IntValue == 11
            && strikeChoice.DynamicVars.Damage.IntValue == 14,
            "Expected upgraded Choice option cards to preserve +3 Block and +4 Damage.");

        var exchange = RegressionTestHarness.MutableForCostTest(new Exchange());
        RegressionTestHarness.Require(
            exchange.CanonicalKeywords.Contains(CardKeyword.Exhaust)
            && exchange.Keywords.Contains(CardKeyword.Exhaust)
            && exchange.EnergyCost.GetWithModifiers(CostModifiers.Local) == 0,
            "Expected Exchange to cost 0 and Exhaust.");
        exchange.UpgradeInternal();
        RegressionTestHarness.Require(
            exchange.Keywords.Contains(CardKeyword.Exhaust),
            "Expected Exchange to remain Exhaust after upgrade.");

        var manifestPool = SakuraManifestLoop.ManifestPoolCardTypes().ToHashSet();
        RegressionTestHarness.Require(
            SakuraTransparentCardCatalog.TransparentCardTypes.Contains(typeof(Appear))
            && !manifestPool.Contains(typeof(Appear))
            && !SakuraManifestLoop.IsAllowedInManifestPool(typeof(Appear))
            && manifestPool.Contains(typeof(global::SakuraMod.SakuraModCode.Cards.Action))
            && manifestPool.Contains(typeof(Choice))
            && manifestPool.Contains(typeof(Exchange)),
            "Expected Manifest pool to exclude Appear while retaining Action, Choice, and Exchange.");
        RegressionTestHarness.Require(
            SakuraManifestLoop.RandomPoolCardTypes().ToHashSet().SetEquals(manifestPool.Append(typeof(Appear))),
            "Expected Appear's random turn-start pool to be the Manifest pool plus Appear itself.");
    }

    [Fact]
    public void HailAddsDamageAndFrostbitePerSpentCharge()
    {
        var hail = new Hail();
        RegressionTestHarness.Require(
            HailRules.Damage(hail, 0) == 8
            && HailRules.Damage(hail, 3) == 14
            && HailRules.Frostbite(hail, 3) == 3,
            "Expected Hail to deal 8 plus 2 per spent charge and apply 1 Frostbite per spent charge.");

        var upgraded = RegressionTestHarness.MutableForCostTest(new Hail());
        upgraded.UpgradeInternal();
        RegressionTestHarness.Require(
            HailRules.Damage(upgraded, 3) == 17,
            "Expected upgraded Hail to raise only its base damage to 11.");
    }

    [Fact]
    public void SpellLeiDiNumericContractHolds()
    {
        var leiDi = new SpellLeiDi();
        RegressionTestHarness.Require(
            leiDi.DynamicVars.Damage.IntValue == 6
            && leiDi.DynamicVars.Block.IntValue == 2,
            "Expected SpellLeiDi to deal 6 damage and grant 2 Block.");
    }
}
