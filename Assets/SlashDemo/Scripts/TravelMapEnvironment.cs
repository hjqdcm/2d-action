using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlashDemo
{
    public enum TravelDestination { Manor, AscensionPlatform, Wilderness, HealingLodge, Market, FinalBattle, Tribulation, ScriptureLibrary, HiddenCavern, SectPlaza }

    // All coordinates use the artwork's 1536 x 1024 reference, like the manor.
    public sealed class TravelMapDefinition
    {
        public readonly TravelDestination destination;
        public readonly string title, resource;
        public readonly Vector2 entry;
        public readonly Rect reservedExit;
        public readonly Vector2[] boundary;
        public readonly Vector2[][] obstacles;

        public TravelMapDefinition(TravelDestination destination, string title, string resource,
            Vector2 entry, Rect reservedExit, Vector2[] boundary, params Vector2[][] obstacles)
        {
            this.destination = destination; this.title = title; this.resource = resource;
            this.entry = entry; this.reservedExit = reservedExit;
            this.boundary = boundary; this.obstacles = obstacles;
        }
        public Vector2 WorldSize => destination switch
        {
            TravelDestination.AscensionPlatform or TravelDestination.HealingLodge => ManorEnvironment.WorldSize * .75f,
            TravelDestination.Wilderness or TravelDestination.FinalBattle or TravelDestination.Tribulation
                or TravelDestination.HiddenCavern or TravelDestination.SectPlaza => new Vector2(36, 24),
            TravelDestination.Market or TravelDestination.ScriptureLibrary => new Vector2(27, 18),
            _ => ManorEnvironment.WorldSize
        };
        public Vector2 Ground(float x, float y)
            => new Vector2((x / 1536f - .5f) * WorldSize.x, (.5f - y / 1024f) * WorldSize.y);
        public Rect GroundRect(Rect pixels)
        {
            Vector2 min = Ground(pixels.xMin, pixels.yMax), max = Ground(pixels.xMax, pixels.yMin);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        public Vector2 Entry => Ground(entry.x, entry.y);
        public Color MistColor => destination switch
        {
            TravelDestination.Wilderness => new Color(0.48f, 0.53f, 0.44f),
            TravelDestination.Tribulation => new Color(0.36f, 0.40f, 0.43f),
            TravelDestination.HiddenCavern => new Color(0.22f, 0.25f, 0.25f),
            _ => new Color(0.70f, 0.74f, 0.70f)
        };
    }

    public static class TravelMaps
    {
        public static readonly Vector2 MarketPortal = new Vector2(758, 850);
        public static readonly Vector2 TribulationCenter = new Vector2(765, 455);
        public static readonly Vector2 ScriptureDesk = new Vector2(1280, 562);
        public static readonly Vector2 ScripturePortal = new Vector2(768, 924);
        public static readonly Vector2 SectPlazaCenter = new Vector2(768, 520);
        public static readonly Vector2 SectPlazaPortal = new Vector2(768, 900);

        static readonly TravelMapDefinition FinalBattle = new TravelMapDefinition(
            TravelDestination.FinalBattle, "关底战场", "SlashDemo/EvilCultivatorArena-v2",
            new Vector2(755, 832), new Rect(660, 970, 205, 25),
            // Trace the courtyard side of the walls, including the approach between the two posts.
            Points(630,167, 887,167, 957,174, 1102,195, 1230,224, 1378,280, 1440,364,
                1469,445, 1462,538, 1430,633, 1390,710, 1325,757, 1205,799, 1064,836,
                934,871, 901,896, 896,998, 620,998, 630,887, 569,877, 438,863,
                357,829, 315,790, 249,758, 173,703, 129,641, 97,561, 79,476, 80,384,
                102,306, 155,245, 242,219, 386,193, 506,171, 630,167));

        public static readonly TravelMapDefinition[] Choices = {
            new TravelMapDefinition(TravelDestination.SectPlaza, "宗门广场", "SlashDemo/SectPlaza-v10",
                new Vector2(768, 695), new Rect(650, 966, 236, 26),
                // Trace the continuous balustrade and the central stair approach.
                Points(530,1014, 1006,1014, 964,861, 945,752, 1467,752, 1117,288,
                    418,288, 69,752, 591,752, 572,861, 530,1014)),
            new TravelMapDefinition(TravelDestination.Wilderness, "低级宗门任务", "SlashDemo/Wilderness-v2",
                new Vector2(810, 865), new Rect(745, 955, 155, 40),
                Points(300,255, 485,205, 705,175, 735,105, 790,35, 900,35,
                    860,150, 960,180, 1120,215, 1255,300, 1285,440, 1310,560,
                    1260,655, 1145,720, 1015,745, 915,820, 925,1005, 730,1005,
                    730,850, 650,785, 455,745, 300,665, 245,525, 185,410, 300,255)),
            new TravelMapDefinition(TravelDestination.HiddenCavern, "山洞 · 讨伐强敌", "SlashDemo/HiddenCavern-v2",
                new Vector2(766, 820), new Rect(695, 970, 146, 24),
                // Keep movement on the open floor, outside the stalagmites and rock piles.
                Points(567,996, 974,996, 955,919, 970,850, 1039,787, 1146,773, 1235,714,
                    1296,657, 1365,625, 1420,546, 1484,488, 1445,418, 1486,370, 1372,323,
                    1322,276, 1227,261, 1125,222, 1045,191, 979,149, 825,145, 716,167, 636,189,
                    535,211, 430,204, 340,231, 248,276, 173,327, 121,380, 71,417, 102,492,
                    130,550, 185,617, 246,670, 327,734, 363,758, 438,801, 524,839, 599,871,
                    584,928, 567,996)),
            new TravelMapDefinition(TravelDestination.AscensionPlatform, "升仙台", "SlashDemo/AscensionPlatform-v1",
                new Vector2(755, 650), new Rect(665, 955, 170, 40),
                Points(580,150, 995,150, 1235,235, 1315,465, 1160,620, 915,685,
                    860,735, 855,1005, 645,1005, 645,780, 665,695, 405,620,
                    190,480, 225,260, 415,188, 580,150)),
            new TravelMapDefinition(TravelDestination.ScriptureLibrary, "藏经阁", "SlashDemo/SectScriptureLibrary-v1",
                new Vector2(768, 765), new Rect(705, 986, 126, 20),
                // Follow the shelf bases and the open threshold onto the stone landing.
                Points(532,1013, 1003,1013, 1003,832, 1458,832, 1320,305, 216,305,
                    78,832, 532,832, 532,1013),
                Points(1186,466, 1216,459, 1227,430, 1341,421, 1360,508, 1256,531, 1243,503, 1201,518),
                Points(232,305, 273,305, 280,329, 232,337),
                Points(1264,305, 1309,305, 1319,329, 1274,337)),
            HealingLodge(),
            new TravelMapDefinition(TravelDestination.Market, "坊市", "SlashDemo/Market-v1",
                new Vector2(758, 890), new Rect(1199, 950, 100, 28),
                // Follow the inside walls, narrowing through the doorway before opening onto the street.
                Points(110,113, 1424,113, 1424,621, 1387,667, 955,667, 923,738, 923,868,
                    996,868, 1062,860, 1062,818, 1486,818, 1486,998, 50,998, 50,818,
                    448,818, 448,860, 514,868, 583,868, 583,738, 551,667, 142,667, 110,621, 110,113),
                Points(219,113, 657,113, 657,157, 584,157, 584,248, 219,248),
                Points(923,349, 1424,349, 1424,492, 1327,492, 1327,552, 923,552),
                Points(142,152, 186,152, 186,222, 142,222),
                Points(1344,152, 1390,152, 1390,222, 1344,222)),
            new TravelMapDefinition(TravelDestination.Tribulation, "渡劫场", "SlashDemo/CultivatorTribulation-v1",
                new Vector2(765, 710), new Rect(690, 970, 120, 24),
                // Keep the upper trail clear of the pines and leave a margin inside the cliff rim.
                Points(646,1000, 840,1000, 866,940, 915,872, 983,833, 1062,791, 1103,754,
                    1210,719, 1326,675, 1380,637, 1300,607, 1249,559, 1307,515, 1374,466,
                    1351,421, 1266,394, 1176,362, 1204,306, 1166,272, 1123,272, 1050,252,
                    1003,226, 948,207, 877,208, 805,205, 722,211, 654,232, 555,255, 491,278,
                    416,294, 350,324, 255,382, 232,415, 163,449, 138,518, 169,545, 136,603,
                    192,632, 281,634, 323,649, 358,700, 418,739, 470,751, 552,773, 590,817,
                    584,880, 622,924, 646,1000))
        };

        [Serializable]
        sealed class AnnotatedLodge
        {
            public int referenceWidth = 0, referenceHeight = 0;
            public Vector2 entry = Vector2.zero;
            public Vector2[] perimeter = Array.Empty<Vector2>();
        }

        static TravelMapDefinition HealingLodge()
        {
            var source = Resources.Load<TextAsset>("SlashDemo/HealingLodgeCollision-v1");
            if (source == null) throw new InvalidOperationException("Missing annotated healing lodge collision layout.");
            var layout = JsonUtility.FromJson<AnnotatedLodge>(source.text);
            if (layout == null || layout.referenceWidth != 1536 || layout.referenceHeight != 1024
                || layout.perimeter.Length < 4 || layout.perimeter[0] != layout.perimeter[layout.perimeter.Length - 1])
                throw new InvalidOperationException("Invalid healing lodge collision reference coordinates.");
            // Beds, stools, cabinets and walls are excluded by the same traced perimeter.
            return new TravelMapDefinition(TravelDestination.HealingLodge, "疗伤医庐", "SlashDemo/HealingLodge-open-v1",
                layout.entry, new Rect(1320, 970, 125, 35), layout.perimeter);
        }

        public static TravelMapDefinition Get(TravelDestination destination)
        {
            if (destination == TravelDestination.FinalBattle) return FinalBattle;
            foreach (var map in Choices) if (map.destination == destination) return map;
            throw new ArgumentOutOfRangeException(nameof(destination));
        }

        static Vector2[] Points(params float[] coordinates)
        {
            var points = new Vector2[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(coordinates[i * 2], coordinates[i * 2 + 1]);
            return points;
        }
    }

    public sealed class TravelMapEnvironment : MonoBehaviour
    {
        const float AscensionGateY = 700;
        const float FinalBattleGateY = 898;
        Sprite paint;
        Sprite gateRoof;
        Material material;
        EdgeCollider2D combatGate;
        Vector2[] boundary, combatBoundary;
        // Only static wilderness packs share a grid. Gated arenas rebuild their own paths.
        internal WildernessNavigation.Grid PackGrid { get; set; }
        public TravelMapDefinition Definition { get; private set; }
        public BoxCollider2D ReservedExit { get; private set; }
        public IReadOnlyList<Vector2> WalkableBoundary => combatGate != null && combatGate.enabled ? combatBoundary : boundary;

        public static TravelMapEnvironment Build(Transform parent, TravelMapDefinition definition)
        {
            var texture = Resources.Load<Texture2D>(definition.resource);
            if (texture == null) throw new InvalidOperationException("Missing travel background: " + definition.resource);
            var root = new GameObject(definition.title).AddComponent<TravelMapEnvironment>();
            root.transform.SetParent(parent, false);
            root.Definition = definition;
            root.paint = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * 0.5f, texture.width / definition.WorldSize.x, 0, SpriteMeshType.FullRect);
            var renderer = root.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = root.paint;
            // Stretch the borderless image to the map size without scaling child colliders.
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = definition.WorldSize;
            renderer.sortingOrder = -10000;
            var shader = Resources.Load<Shader>("SlashDemo/ManorSurface");
            if (shader != null)
            {
                root.material = new Material(shader) { name = definition.title + " surface" };
                root.material.SetInt("_ManorProtectCount", 0);
                root.material.SetFloat("_SceneEdgeFade", definition.destination == TravelDestination.ScriptureLibrary ? 0.02f : 0.045f);
                root.material.SetColor("_SceneEdgeColor", definition.MistColor);
            }
            renderer.sharedMaterial = root.material != null ? root.material : DemoArt.Material;
            var edge = new GameObject("Walkable boundary").AddComponent<EdgeCollider2D>();
            edge.transform.SetParent(root.transform, false);
            root.boundary = root.ToGround(definition.boundary);
            edge.points = root.boundary;
            edge.edgeRadius = 0.03f;
            if (definition.destination == TravelDestination.AscensionPlatform)
                root.BuildCombatGate(AscensionGateY, "Ascension stairs gate");
            else if (definition.destination == TravelDestination.FinalBattle)
                root.BuildCombatGate(FinalBattleGateY, "Final battle gate");
            foreach (var obstacle in definition.obstacles)
            {
                var collider = new GameObject("Furniture footprint").AddComponent<PolygonCollider2D>();
                collider.transform.SetParent(root.transform, false);
                collider.points = root.ToGround(obstacle);
            }
            // A reserved, deliberately unlinked exit. No handler or destination is attached.
            var exit = new GameObject("Reserved exit - unlinked").AddComponent<BoxCollider2D>();
            exit.transform.SetParent(root.transform, false);
            var bounds = definition.GroundRect(definition.reservedExit);
            exit.transform.localPosition = bounds.center;
            exit.size = bounds.size;
            exit.isTrigger = true;
            root.ReservedExit = exit;
            return root;
        }

        void BuildCombatGate(float gatePixelY, string gateName)
        {
            float gateY = Definition.Ground(0, gatePixelY).y;
            var court = new List<Vector2>(boundary.Length);
            var opening = new List<Vector2>(2);
            int count = boundary.Length - (boundary[0] == boundary[boundary.Length - 1] ? 1 : 0);
            // Close the courtyard at the same two points used for the invisible collider.
            for (int i = 0, previous = count - 1; i < count; previous = i++)
            {
                Vector2 a = boundary[previous], b = boundary[i];
                bool above = b.y >= gateY;
                if ((a.y >= gateY) != above)
                {
                    float t = (gateY - a.y) / (b.y - a.y);
                    var crossing = new Vector2(Mathf.Lerp(a.x, b.x, t), gateY);
                    court.Add(crossing);
                    opening.Add(crossing);
                }
                if (above) court.Add(b);
            }
            combatBoundary = court.ToArray();
            combatGate = new GameObject(gateName).AddComponent<EdgeCollider2D>();
            combatGate.transform.SetParent(transform, false);
            combatGate.points = opening.ToArray();
            combatGate.edgeRadius = .03f;
        }

        internal void ReleaseCombatGate()
        {
            if (combatGate != null) combatGate.enabled = false;
        }

        void Start()
        {
            // OverrideGeometry must run in the player loop, including when a
            // validation/editor callback initiates travel.
            if (Definition.destination == TravelDestination.HealingLodge) BuildGateRoof(paint.texture);
        }

        void BuildGateRoof(Texture2D texture)
        {
            // Register a silhouette from the original painting. A full rectangular
            // crop would incorrectly paint courtyard floor over the character.
            var pixels = new Rect(1090, 590, 278, 180);
            float scaleX = texture.width / 1536f, scaleY = texture.height / 1024f;
            gateRoof = Sprite.Create(texture,
                new Rect(pixels.x * scaleX, (1024 - pixels.yMax) * scaleY, pixels.width * scaleX, pixels.height * scaleY),
                Vector2.one * 0.5f, texture.width / Definition.WorldSize.x, 0, SpriteMeshType.FullRect);
            gateRoof.name = "Healing lodge gate roof silhouette";
            ManorMaskGeometry.Apply(gateRoof, pixels, ManorMaskGeometry.Outline(
                1094,700, 1108,697, 1108,685, 1121,688, 1130,679, 1155,674,
                1193,656, 1230,637, 1267,616, 1292,604, 1309,596, 1313,605,
                1311,618, 1326,615, 1343,601, 1350,596, 1350,608, 1356,619,
                1353,631, 1352,641, 1354,651, 1352,669, 1339,680, 1326,688,
                1311,696, 1289,706, 1260,723, 1229,740, 1202,754, 1188,758,
                1171,750, 1154,736, 1132,731, 1115,722, 1097,723, 1092,716));
            var roof = new GameObject("Gate roof - overhead occlusion").AddComponent<SpriteRenderer>();
            roof.transform.SetParent(transform, false);
            roof.transform.localPosition = Definition.GroundRect(pixels).center;
            roof.sprite = gateRoof;
            roof.sharedMaterial = material != null ? material : DemoArt.Material;
            // The roof is above this passage even when the actor's feet are south
            // of it. Keep it above actor depth sorting, with no ground collider.
            roof.sortingOrder = 10000;
        }

        Vector2[] ToGround(Vector2[] reference)
        {
            var points = new Vector2[reference.Length];
            for (int i = 0; i < points.Length; i++) points[i] = Definition.Ground(reference[i].x, reference[i].y);
            return points;
        }

        void OnDestroy()
        {
            if (paint != null) Destroy(paint);
            if (gateRoof != null) Destroy(gateRoof);
            if (material != null) Destroy(material);
        }
    }
}
