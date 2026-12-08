using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Crypt
{
    public sealed class CryptSetPieces : MonoBehaviour
    {
        public const float PassageDuration = 2.65f;
        public CryptChapter chapter;
        public Material energy;
        public Vector3[] passageRoute;
        public Transform[] gateBars;
        public GameObject[] passageTorches;
        public CryptMemoryFigure[] villagers;

        static readonly Color PassageColor = new Color(2.1f, .24f, .09f);
        static readonly Color ShieldColor = new Color(2.4f, .12f, .34f);
        const float MemoryDuration = 3.4f, RuptureDuration = 1.15f;
        float memoryTime = -1, passageTime = -1, burstTime = -1;
        bool memorySeen;
        Vector3[] barPositions;
        float[] routeDistances;
        float routeLength;
        Vector3 shieldOrigin, conduitOrigin;
        LineRenderer passageRibbon, ritualRibbon;
        MaterialPropertyBlock ribbonTint;
        Light travelingLight, ruptureLight;
        CryptSoundscape sound;
        DemoHealth health;

        public bool MemoryPlaying => memoryTime >= 0;
        public bool PassageOpening => passageTime >= 0;
        public bool DoubleBreakActive => burstTime >= 0 && burstTime < RuptureDuration;

        void Awake()
        {
            sound = chapter.GetComponent<CryptSoundscape>();
            health = chapter.GetComponent<DemoHealth>();
            barPositions = new Vector3[gateBars.Length];
            for (int i = 0; i < gateBars.Length; i++) barPositions[i] = gateBars[i].localPosition;
            routeDistances = new float[passageRoute.Length];
            for (int i = 1; i < passageRoute.Length; i++)
                routeDistances[i] = routeDistances[i - 1] + Vector3.Distance(passageRoute[i - 1], passageRoute[i]);
            routeLength = routeDistances[routeDistances.Length - 1];
            passageRibbon = CreateRibbon("Old seal to north gate", .115f);
            ritualRibbon = CreateRibbon("Ritual current", .15f);
            travelingLight = CreateLight("Seal flash", PassageColor, 4.5f);
            ruptureLight = CreateLight("Conduit backflow flash", ShieldColor, 5.5f);
            ribbonTint = new MaterialPropertyBlock();
        }

        LineRenderer CreateRibbon(string label, float width)
        {
            var ribbon = new GameObject(label).AddComponent<LineRenderer>();
            ribbon.transform.SetParent(transform);
            ribbon.sharedMaterial = energy;
            ribbon.useWorldSpace = true;
            ribbon.positionCount = 36;
            ribbon.widthMultiplier = width;
            ribbon.numCapVertices = 4;
            ribbon.numCornerVertices = 2;
            ribbon.shadowCastingMode = ShadowCastingMode.Off;
            ribbon.receiveShadows = false;
            ribbon.enabled = false;
            return ribbon;
        }

        Light CreateLight(string label, Color color, float range)
        {
            var light = new GameObject(label).AddComponent<Light>();
            light.transform.SetParent(transform);
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        void Update()
        {
            if (DemoGameplayGate.WorldBlocked || chapter.PreparationOpen || chapter.ModalOpen || Time.deltaTime <= 0) return;
            if (health.IsDead) return;

            Vector3 player = chapter.transform.position;
            bool onReturn = chapter.progress.infected && !chapter.progress.echoAttuned && !chapter.progress.InCombat;
            if (onReturn && !memorySeen && player.z >= 13.5f && player.z <= 17.5f && Mathf.Abs(player.x) < 5.5f)
            {
                memorySeen = true;
                memoryTime = 0;
                sound.Cue("memory");
            }
            if (MemoryPlaying)
            {
                memoryTime += Time.deltaTime;
                float opacity = Mathf.SmoothStep(0, 1, memoryTime / .42f) *
                    (1 - Mathf.SmoothStep(0, 1, (memoryTime - 2.3f) / 1.1f));
                foreach (var villager in villagers) villager.Sample(memoryTime, opacity);
                if (!onReturn || memoryTime >= MemoryDuration) HideMemory();
            }

            if (PassageOpening) UpdatePassage();
            if (DoubleBreakActive)
            {
                burstTime += Time.deltaTime;
                ShowCurrent(shieldOrigin, conduitOrigin, Mathf.Clamp01(burstTime / .74f), 1 - burstTime / RuptureDuration, ShieldColor);
                ruptureLight.enabled = DoubleBreakActive;
                ruptureLight.transform.position = ritualRibbon.GetPosition(ritualRibbon.positionCount - 1);
                ruptureLight.intensity = 3.6f * Mathf.Max(0, 1 - burstTime / RuptureDuration);
                if (!DoubleBreakActive) ritualRibbon.enabled = false;
            }
        }

        public void OpenPassage()
        {
            passageTime = 0;
            HideMemory();
            sound.Cue("attune");
            DrawPassage();
        }

        void UpdatePassage()
        {
            float previous = passageTime;
            passageTime += Time.deltaTime;
            if (previous < 1.55f && passageTime >= 1.55f) sound.Cue("gate");
            DrawPassage();
            if (passageTime >= PassageDuration)
            {
                passageTime = -1;
                passageRibbon.enabled = false;
                travelingLight.enabled = false;
                chapter.echoGate.SetActive(false);
                chapter.OnPassageOpened();
            }
        }

        void DrawPassage()
        {
            float distance = Mathf.Clamp01(passageTime / 1.65f) * routeLength;
            passageRibbon.enabled = passageTime < 2.35f;
            if (passageRibbon.enabled)
            {
                TintRibbon(passageRibbon, PassageColor, 1 - Mathf.InverseLerp(1.65f, 2.35f, passageTime), 0);
                for (int i = 0; i < passageRibbon.positionCount; i++)
                    passageRibbon.SetPosition(i, RoutePoint(Mathf.Max(0, distance - 4.7f * (1 - i / 35f))));
            }
            travelingLight.enabled = passageRibbon.enabled;
            travelingLight.transform.position = RoutePoint(distance) + Vector3.up * .45f;
            travelingLight.intensity = 4 * (1 - Mathf.InverseLerp(1.65f, 2.35f, passageTime));
            for (int i = 0; i < passageTorches.Length; i++)
                passageTorches[i].SetActive(passageTime >= .28f + i * .39f);
            for (int i = 0; i < gateBars.Length; i++)
            {
                float delay = Mathf.Abs(i - (gateBars.Length - 1) * .5f) * .074f;
                float rise = Mathf.SmoothStep(0, 1, (passageTime - 1.45f - delay) / .83f);
                gateBars[i].localPosition = barPositions[i] + Vector3.up * (2.95f * rise);
            }
        }

        Vector3 RoutePoint(float distance)
        {
            for (int i = 1; i < passageRoute.Length; i++)
                if (distance <= routeDistances[i])
                    return Vector3.Lerp(passageRoute[i - 1], passageRoute[i],
                        Mathf.InverseLerp(routeDistances[i - 1], routeDistances[i], distance));
            return passageRoute[passageRoute.Length - 1];
        }

        public void ShowGuardianCharge(Vector3 shield, Vector3 conduit, float seconds)
        {
            if (seconds < .38f || seconds >= 3.65f) { EndGuardianCharge(); return; }
            float fraction = Mathf.Repeat((seconds - .38f) / 1.22f, 1);
            ShowCurrent(conduit, shield, fraction, (1 - Mathf.InverseLerp(3.1f, 3.65f, seconds)) * .82f, PassageColor);
        }

        public void EndGuardianCharge()
        {
            if (!DoubleBreakActive && ritualRibbon) ritualRibbon.enabled = false;
        }

        public void ShowDoubleBreak(Vector3 shield, Vector3 conduit)
        {
            shieldOrigin = shield;
            conduitOrigin = conduit;
            burstTime = 0;
            sound.Cue("backflow");
            ShowCurrent(shieldOrigin, conduitOrigin, 0, 1, ShieldColor);
        }

        void ShowCurrent(Vector3 from, Vector3 to, float progress, float alpha, Color color)
        {
            ritualRibbon.enabled = alpha > 0;
            TintRibbon(ritualRibbon, color, alpha, .04f);
            for (int i = 0; i < ritualRibbon.positionCount; i++)
            {
                float t = Mathf.Clamp01(progress - .42f * (1 - i / 35f));
                float arc = Mathf.Sin(t * Mathf.PI);
                Vector3 curl = (Vector3.up * .8f + Vector3.Cross(Vector3.up, (to - from).normalized) * .38f) * arc;
                ritualRibbon.SetPosition(i, Vector3.Lerp(from, to, t) + curl);
            }
        }

        void TintRibbon(LineRenderer ribbon, Color tint, float opacity, float tailOpacity)
        {
            ribbonTint.SetColor("_BaseColor", tint);
            ribbon.SetPropertyBlock(ribbonTint);
            ribbon.startColor = new Color(1, 1, 1, opacity * tailOpacity);
            ribbon.endColor = new Color(1, 1, 1, Mathf.Clamp01(opacity));
        }

        void HideMemory()
        {
            memoryTime = -1;
            foreach (var villager in villagers) villager.Sample(0, 0);
        }

        public void SyncPassage()
        {
            if (!PassageOpening)
                foreach (var torch in passageTorches) torch.SetActive(chapter.progress.echoAttuned);
        }

        public void ResetTransient(bool resetMemory = false)
        {
            if (!ritualRibbon) return;
            HideMemory();
            if (resetMemory) memorySeen = false;
            if (PassageOpening) chapter.echoGate.SetActive(!chapter.progress.echoAttuned);
            passageTime = burstTime = -1;
            for (int i = 0; i < gateBars.Length; i++) gateBars[i].localPosition = barPositions[i];
            passageRibbon.enabled = ritualRibbon.enabled = false;
            travelingLight.enabled = ruptureLight.enabled = false;
            SyncPassage();
        }
    }
}
