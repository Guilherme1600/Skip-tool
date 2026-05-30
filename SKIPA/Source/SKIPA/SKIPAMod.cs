using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;

namespace SKIPA
{
    // ─────────────────────────────────────────────
    //  MOD SETTINGS
    // ─────────────────────────────────────────────
    public class SKIPASettings : ModSettings
    {
        public int immigrantCount = 5;
        public string xenotypeMode = "colony";
        public List<string> customXenotypes = new List<string>();

        public override void ExposeData()
        {
            Scribe_Values.Look(ref immigrantCount, "immigrantCount", 5);
            Scribe_Values.Look(ref xenotypeMode, "xenotypeMode", "colony");
            Scribe_Collections.Look(ref customXenotypes, "customXenotypes", LookMode.Value);
            if (customXenotypes == null) customXenotypes = new List<string>();
            base.ExposeData();
        }
    }

    // ─────────────────────────────────────────────
    //  MOD ENTRY POINT
    // ─────────────────────────────────────────────
    public class SKIPAMod : Mod
    {
        public static SKIPASettings Settings;
        private string immigrantCountBuffer;
        private Vector2 xenoScrollPos;

        public SKIPAMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<SKIPASettings>();
        }

        public override string SettingsCategory() => "SKIPA";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("SKIPA_ImmigrantCount".Translate());
            listing.Gap(4f);

            if (immigrantCountBuffer == null)
                immigrantCountBuffer = Settings.immigrantCount.ToString();

            immigrantCountBuffer = listing.TextEntryLabeled(
                "SKIPA_ImmigrantCountLabel".Translate() + "  ",
                immigrantCountBuffer);

            if (int.TryParse(immigrantCountBuffer, out int parsed) && parsed > 0)
                Settings.immigrantCount = parsed;

            listing.Gap(12f);
            listing.Label("SKIPA_XenotypeModeLabel".Translate());
            listing.Gap(4f);

            if (listing.RadioButton("SKIPA_XenoColony".Translate(), Settings.xenotypeMode == "colony"))
                Settings.xenotypeMode = "colony";
            if (listing.RadioButton("SKIPA_XenoRandom".Translate(), Settings.xenotypeMode == "random"))
                Settings.xenotypeMode = "random";
            if (listing.RadioButton("SKIPA_XenoCustom".Translate(), Settings.xenotypeMode == "custom"))
                Settings.xenotypeMode = "custom";

            if (Settings.xenotypeMode == "custom")
            {
                listing.Gap(8f);
                listing.Label("SKIPA_CustomXenoTitle".Translate());

                var allXenotypes = DefDatabase<XenotypeDef>.AllDefsListForReading;
                float scrollHeight = allXenotypes.Count * 28f;
                Rect scrollViewRect = listing.GetRect(Mathf.Min(scrollHeight + 8f, 200f));
                Rect contentRect = new Rect(0f, 0f, scrollViewRect.width - 20f, scrollHeight);
                Widgets.BeginScrollView(scrollViewRect, ref xenoScrollPos, contentRect);

                float y = 0f;
                foreach (var xeno in allXenotypes)
                {
                    bool selected = Settings.customXenotypes.Contains(xeno.defName);
                    bool newVal = selected;
                    Widgets.CheckboxLabeled(
                        new Rect(0f, y, contentRect.width, 24f),
                        xeno.label.CapitalizeFirst(),
                        ref newVal);
                    if (newVal != selected)
                    {
                        if (newVal) Settings.customXenotypes.Add(xeno.defName);
                        else Settings.customXenotypes.Remove(xeno.defName);
                    }
                    y += 28f;
                }
                Widgets.EndScrollView();
            }

            listing.Gap(12f);
            listing.Label("SKIPA_SettingsNote".Translate());
            listing.End();
            Settings.Write();
        }
    }

    // ─────────────────────────────────────────────
    //  TIME SKIP
    // ─────────────────────────────────────────────
    public static class SKIPATimeSkipper
    {
        // Full simulation — events, aging, seasons, raids, everything
        public static void SkipTicks(int ticks, string label)
        {
            if (Current.Game == null) return;

            TimeSpeed prevSpeed = Find.TickManager.CurTimeSpeed;
            Find.TickManager.Pause();

            int target = Find.TickManager.TicksGame + ticks;
            while (Find.TickManager.TicksGame < target)
                Find.TickManager.DoSingleTick();

            Find.TickManager.CurTimeSpeed = prevSpeed;
            Messages.Message("SKIPA_SkipDone".Translate(label), MessageTypeDefOf.NeutralEvent);
        }

        // Age-only simulation — only advances biological age of all colonists
        public static void SkipAgeOnly(int ticks, string label)
        {
            if (Current.Game == null) return;

            var map = Find.CurrentMap;
            if (map == null) return;

            // Advance the game clock (date shown on screen) without simulating events.
            // This makes the calendar and year counter update to match the age skip.
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + ticks);

            // Advance biological and chronological age of every flesh pawn on the map
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.RaceProps != null && pawn.RaceProps.IsFlesh && pawn.ageTracker != null)
                {
                    pawn.ageTracker.AgeBiologicalTicks    += ticks;
                    pawn.ageTracker.AgeChronologicalTicks += ticks;
                    // life stage (child/adult/elder) recalculates automatically on next tick
                }
            }

            Messages.Message("SKIPA_AgeSkipDone".Translate(label), MessageTypeDefOf.NeutralEvent);
        }
    }

    // ─────────────────────────────────────────────
    //  MAIN TAB WINDOW
    // ─────────────────────────────────────────────
    public class MainTabWindow_SKIPA : MainTabWindow
    {
        // Toggle stored here so it persists while the game is open
        // (resets on game restart which is fine)
        public static bool ageOnlyMode = false;

        public override Vector2 RequestedTabSize => new Vector2(580f, 110f);

        public override void DoWindowContents(Rect inRect)
        {
            float btnSize  = 64f;
            float spacing  = 8f;
            

            // 6 skip buttons + 1 toggle button
            float totalWidth = 7 * btnSize + 6 * spacing;
            float startX = (inRect.width - totalWidth) / 2f;
            float y = (inRect.height - btnSize) / 2f;

            // ── Skip buttons ──────────────────────
            DrawSkipButton(startX + 0 * (btnSize + spacing), y, btnSize,
                "1d",         "SKIPA_Skip1DayTip",
                () => DoSkip(GenDate.TicksPerDay,       "1 " + "SKIPA_Day".Translate()));

            DrawSkipButton(startX + 1 * (btnSize + spacing), y, btnSize,
                "week",       "SKIPA_SkipWeekTip",
                () => DoSkip(GenDate.TicksPerDay * 5,   "1 " + "SKIPA_Week".Translate()));

            DrawSkipButton(startX + 2 * (btnSize + spacing), y, btnSize,
                "month",      "SKIPA_SkipMonthTip",
                () => DoSkip(GenDate.TicksPerDay * 15,  "1 " + "SKIPA_Month".Translate()));

            DrawSkipButton(startX + 3 * (btnSize + spacing), y, btnSize,
                "1y",         "SKIPA_Skip1YearTip",
                () => DoSkip(GenDate.TicksPerDay * 60,  "1 " + "SKIPA_Year".Translate()));

            DrawSkipButton(startX + 4 * (btnSize + spacing), y, btnSize,
                "10y",        "SKIPA_Skip10YearTip",
                () => DoSkip(GenDate.TicksPerDay * 600, "10 " + "SKIPA_Years".Translate()));

            DrawSkipButton(startX + 5 * (btnSize + spacing), y, btnSize,
                "imigrante",  "SKIPA_ImmigrantTip",
                SpawnImmigrants);

            // ── Age-only toggle button ─────────────
            // Lights up when active
            float toggleX = startX + 6 * (btnSize + spacing);
            Rect toggleRect = new Rect(toggleX, y, btnSize, btnSize);
            Color toggleColor = ageOnlyMode
                ? new Color(1f, 0.85f, 0.1f)   // yellow = age only active
                : new Color(0.5f, 0.5f, 0.5f); // grey = full sim

            var ageTex = ContentFinder<Texture2D>.Get("UI/SKIPA/age", false);
            if (ageTex != null)
            {
                if (Widgets.ButtonImage(toggleRect, ageTex, toggleColor, Color.white))
                    ageOnlyMode = !ageOnlyMode;
            }
            else
            {
                GUI.color = toggleColor;
                if (GUI.Button(toggleRect, ageOnlyMode ? "AGE" : "ALL"))
                    ageOnlyMode = !ageOnlyMode;
                GUI.color = Color.white;
            }

            string toggleTip = ageOnlyMode
                ? "SKIPA_AgeOnlyActive".Translate()
                : "SKIPA_AgeOnlyInactive".Translate();
            TooltipHandler.TipRegion(toggleRect, toggleTip);
        }

        private void DoSkip(int ticks, string label)
        {
            if (ageOnlyMode)
                SKIPATimeSkipper.SkipAgeOnly(ticks, label);
            else
                SKIPATimeSkipper.SkipTicks(ticks, label);
        }

        private void DrawSkipButton(float x, float y, float size,
            string texName, string tipKey, Action onClick)
        {
            // texName matches the actual filename without extension
            // e.g. "1d" looks for Textures/UI/SKIPA/1d.png
            var tex  = ContentFinder<Texture2D>.Get("UI/SKIPA/" + texName, false);
            var rect = new Rect(x, y, size, size);

            if (tex != null)
            {
                if (Widgets.ButtonImage(rect, tex, Color.white, GenUI.MouseoverColor))
                    onClick();
            }
            else
            {
                if (GUI.Button(rect, texName))
                    onClick();
            }

            TooltipHandler.TipRegion(rect, tipKey.Translate());
        }

        // ── IMMIGRANTS ─────────────────────────────
        private void SpawnImmigrants()
        {
            var map = Find.CurrentMap;
            if (map == null) return;

            int count = SKIPAMod.Settings.immigrantCount;
            if (count <= 0) count = 1;

            if (count > 500)
            {
                Find.WindowStack.Add(new Dialog_MessageBox(
                    "SKIPA_LargeImmigrantWarning".Translate(count),
                    "SKIPA_Confirm".Translate(), () => DoSpawnImmigrants(map, count),
                    "SKIPA_Cancel".Translate(), null));
                return;
            }
            DoSpawnImmigrants(map, count);
        }

        private void DoSpawnImmigrants(Map map, int count)
        {
            IntVec3 spawnSpot = CellFinder.RandomEdgeCell(map);

            for (int i = 0; i < count; i++)
            {
                XenotypeDef xenotype = PickXenotype(map);

                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    kind:                 PawnKindDefOf.Colonist,
                    faction:              Faction.OfPlayer,
                    forceGenerateNewPawn: true,
                    forcedXenotype:       xenotype
                ));

                IntVec3 cell = CellFinder.RandomClosewalkCellNear(spawnSpot, map, 8);
                GenSpawn.Spawn(pawn, cell, map);
            }

            Find.LetterStack.ReceiveLetter(
                "SKIPA_ImmigrantLetterLabel".Translate(count),
                "SKIPA_ImmigrantLetterText".Translate(count),
                LetterDefOf.PositiveEvent,
                new LookTargets(spawnSpot, map));

            Messages.Message(
                "SKIPA_ImmigrantsArrived".Translate(count),
                MessageTypeDefOf.PositiveEvent);
        }

        private XenotypeDef PickXenotype(Map map)
        {
            var settings = SKIPAMod.Settings;

            if (settings.xenotypeMode == "random")
                return DefDatabase<XenotypeDef>.AllDefsListForReading.RandomElement();

            if (settings.xenotypeMode == "custom" && settings.customXenotypes.Count > 0)
            {
                var def = DefDatabase<XenotypeDef>.GetNamedSilentFail(
                    settings.customXenotypes.RandomElement());
                if (def != null) return def;
            }

            var colonists = map.mapPawns.FreeColonists;
            if (colonists.Any())
            {
                var top = colonists
                    .Where(p => p.genes?.Xenotype != null)
                    .GroupBy(p => p.genes.Xenotype)
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault();
                if (top != null) return top.Key;
            }

            return XenotypeDefOf.Baseliner;
        }
    }
}
