using UnityEngine;

namespace SlashDemo
{
    public sealed class FoxDemon : MonoBehaviour
    {
        public const string DisplayName = "三尾赤狐";
        public const string ArtResource = "SlashDemo/RedFoxElite-v1";
        const float Height = 2.65f;
        const float Radius = .68f;
        const float MoveSpeed = 3.65f;
        Sprite art;
        SlashEnemy enemy;
        public FoxModel Model { get; private set; }
        SlashTuningSettings tuning;

        public int Life { get; private set; } = 1;
        public const int TotalLives = 3;
        internal const int FirstLifeHealth = 500, SecondLifeHealth = 600, ThirdLifeHealth = 800;
        internal int LifeHealth => Life switch { 1 => FirstLifeHealth, 2 => SecondLifeHealth, _ => ThirdLifeHealth };

        internal bool AdvanceLife()
        {
            if (Life == TotalLives) return false;
            Life++;
            ApplyAttackTuning(tuning ?? new SlashTuningSettings());
            return true;
        }

        internal static Texture2D LoadArt()
        {
            var texture = Resources.Load<Texture2D>(ArtResource);
            if (texture == null) throw new System.InvalidOperationException("Missing red fox artwork: " + ArtResource);
            return texture;
        }

        internal static Sprite CreateSprite(Texture2D texture, float height)
            => Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.62f, .17f), texture.height / height, 0, SpriteMeshType.FullRect);

        internal static void Spawn(SlashArena arena, TravelMapEnvironment map, Texture2D texture)
        {
            var root = new GameObject(DisplayName);
            root.SetActive(false);
            root.transform.SetParent(map.transform, false);
            root.transform.position = map.Definition.Ground(804, 510);
            var body = DemoArt.Body(root, Radius, 3);
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            root.AddComponent<WildernessNavigation>().Initialize(map, body, Radius);

            var fox = root.AddComponent<FoxDemon>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            DemoArt.Shape("Shadow", visual, "Disk", Vector2.zero, Vector2.one, new Color(0, 0, 0, .32f));
            fox.art = CreateSprite(texture, Height);
            var skin = new GameObject("Fox skin").AddComponent<SpriteRenderer>();
            skin.transform.SetParent(visual, false);
            skin.sprite = fox.art;
            skin.sharedMaterial = DemoArt.Material;

            fox.enemy = root.AddComponent<SlashEnemy>();
            fox.enemy.maxHealth = fox.LifeHealth;
            fox.enemy.moveSpeed = MoveSpeed;
            root.AddComponent<ObliqueActor>().CreatureHeight = Height;
            var animation = root.AddComponent<FoxAnimation>();
            animation.Initialize(skin, fox.enemy, arena);
            fox.Model = animation.Model;
            root.SetActive(true);
            arena.RegisterEnemy(fox.enemy);
            if (arena.Tuning != null) arena.Tuning.ApplyEnemy(fox.enemy);
            else fox.ApplyAttackTuning(new SlashTuningSettings());
        }

        internal void ApplyAttackTuning(SlashTuningSettings settings)
        {
            tuning = settings;
            int increase = Life - 1;
            enemy.moveSpeed = MoveSpeed * settings.enemySpeedMultiplier * (1 + .12f * increase);
            enemy.damage = Mathf.RoundToInt(settings.enemyDamage * 1.65f * (1 + .16f * increase));
        }

        void OnDestroy() { if (art != null) Destroy(art); }
    }
}
