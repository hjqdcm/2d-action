using System.Collections.Generic;
using UnityEngine;

namespace SlashDemo
{
    // Shared body-sized pathfinding and swept collision for wilderness creatures.
    public sealed class WildernessNavigation : MonoBehaviour
    {
        TravelMapEnvironment map;
        Rigidbody2D body;
        float Radius;
        const float Cell = .65f;
        float nextRoute;
        internal sealed class Grid
        {
            public readonly float radius;
            public readonly List<Vector2> nodes = new List<Vector2>();
            // Four neighbors per node in left, right, up, down order.
            public int[] links;
            public Grid(float radius) { this.radius = radius; }
        }

        Grid graph;
        int[] previous;
        readonly Queue<int> queue = new Queue<int>();
        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(16);
        ContactFilter2D filter;
        CircleCollider2D own;
        readonly List<Vector2> route = new List<Vector2>();
        public void Initialize(TravelMapEnvironment environment, Rigidbody2D physicsBody, float radius)
        {
            map = environment; body = physicsBody; Radius = radius;
            own = GetComponent<CircleCollider2D>();
            filter.SetLayerMask(Physics2D.DefaultRaycastLayers);
            filter.useTriggers = false;
        }

        // The list overload reuses storage but can still grow in a crowded sweep.
        List<RaycastHit2D> Sweep(Vector2 start, float radius, Vector2 direction, float distance)
        {
            Physics2D.CircleCast(start, radius, direction, filter, hits, distance);
            return hits;
        }

        internal void InvalidateRoute()
        {
            if (map && map.PackGrid == graph) map.PackGrid = null;
            graph = null;
            route.Clear();
            nextRoute = 0;
        }

        public Vector2 ChaseDirection(Vector2 from, Vector2 target)
        {
            if (Clear(from, target)) { route.Clear(); return (target - from).normalized; }
            if (Time.time >= nextRoute)
            {
                nextRoute = Time.time + 0.6f;
                if (graph == null) BuildNavigation();
                FindRoute(from, target);
            }
            while (route.Count > 0 && Vector2.Distance(from, route[0]) < 0.22f) route.RemoveAt(0);
            // Smooth the grid path while keeping the complete body inside the boundary.
            while (route.Count > 1 && Clear(from, route[1])) route.RemoveAt(0);
            return route.Count > 0 ? (route[0] - from).normalized : Vector2.zero;
        }

        // Kinematic bodies need an explicit sweep to remain blocked by walls and other creatures.
        // Slide along contacts instead of stopping all movement when approaching at an angle.
        public Vector2 ConstrainVelocity(Vector2 velocity, float dt, bool slide = true)
        {
            if (dt <= 0 || velocity.sqrMagnitude < .000001f) return Vector2.zero;
            const float skin = .015f;
            Vector2 start = body.position, position = start, remaining = velocity * dt;
            for (int step = 0; step < 3 && remaining.sqrMagnitude > .000001f; step++)
            {
                float length = remaining.magnitude, nearest = length;
                Vector2 direction = remaining / length, normal = Vector2.zero;
                foreach (var hit in Sweep(position, Radius, direction, length + skin))
                {
                    var obstacle = hit.collider;
                    if (obstacle.isTrigger || obstacle.transform.IsChildOf(transform)
                        || Physics2D.GetIgnoreCollision(own, obstacle)) continue;
                    Vector2 contactNormal = hit.normal;
                    if (hit.distance == 0)
                    {
                        Vector2 away = position - obstacle.ClosestPoint(position);
                        if (away.sqrMagnitude > .000001f) contactNormal = away.normalized;
                    }
                    if (Vector2.Dot(direction, contactNormal) >= -.001f) continue;
                    float travel = Mathf.Max(0, hit.distance - skin);
                    if (travel >= nearest) continue;
                    nearest = travel; normal = contactNormal;
                }
                position += direction * nearest;
                if (!slide || normal == Vector2.zero) break;
                remaining -= direction * nearest;
                remaining -= normal * Mathf.Min(0, Vector2.Dot(remaining, normal));
            }
            return (position - start) / dt;
        }

        internal bool Clear(Vector2 a, Vector2 b)
        {
            Vector2 delta = b - a;
            float distance = delta.magnitude;
            Vector2 direction = delta.normalized;
            bool touchesPadding = false;
            foreach (var hit in Sweep(a, Radius + .04f, direction, distance))
            {
                if (!IsMapObstacle(hit.collider)) continue;
                if (hit.distance > 0) return false;
                touchesPadding = true;
            }

            // A body stopped by the movement sweep can sit inside the route's extra clearance.
            // Sweep the full path at body size to catch later segments of the same boundary.
            if (touchesPadding)
                foreach (var hit in Sweep(a, Radius, direction, distance))
                    if (IsMapObstacle(hit.collider)) return false;
            return true;
        }

        bool IsMapObstacle(Collider2D collider)
            => !collider.isTrigger && collider.transform.IsChildOf(map.transform)
                && !collider.TryGetComponent<SlashEnemy>(out _);

        internal float ProjectileReach(Vector2 start, Vector2 direction, float reach, float radius)
        {
            foreach (var hit in Sweep(start, radius, direction, reach))
                if (IsMapObstacle(hit.collider)) reach = Mathf.Min(reach, Mathf.Max(0, hit.distance - .025f));
            return reach;
        }

        public bool Walkable(Vector2 p)
        {
            var boundary = map.WalkableBoundary;
            p = map.transform.InverseTransformPoint(p);
            bool inside = false;
            for (int i = 0, j = boundary.Count - 1; i < boundary.Count; j = i++)
            {
                Vector2 a = boundary[j], b = boundary[i];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
                Vector2 edge = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, edge) / Mathf.Max(0.00001f, edge.sqrMagnitude));
                if (Vector2.Distance(p, a + t * edge) < Radius + 0.06f) return false;
            }
            return inside;
        }

        void BuildNavigation()
        {
            bool share = map.Definition.destination == TravelDestination.Wilderness;
            if (share && map.PackGrid != null && map.PackGrid.radius == Radius)
            {
                graph = map.PackGrid;
                return;
            }
            graph = new Grid(Radius);
            var nodes = graph.nodes;
            int width = Mathf.CeilToInt(map.Definition.WorldSize.x / Cell) + 1;
            int height = Mathf.CeilToInt(map.Definition.WorldSize.y / Cell) + 1;
            var grid = new int[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    var p = new Vector2(x * Cell, y * Cell) - map.Definition.WorldSize / 2;
                    grid[x, y] = Walkable(p) ? nodes.Count : -1;
                    if (grid[x, y] >= 0) nodes.Add(p);
                }
            graph.links = new int[nodes.Count * 4];
            int Neighbor(int source, int x, int y)
            {
                if (x < 0 || x >= width || y < 0 || y >= height) return -1;
                int id = grid[x, y];
                return id >= 0 && Clear(nodes[source], nodes[id]) ? id : -1;
            }
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    int id = grid[x, y];
                    if (id < 0) continue;
                    graph.links[id * 4] = Neighbor(id, x - 1, y);
                    graph.links[id * 4 + 1] = Neighbor(id, x + 1, y);
                    graph.links[id * 4 + 2] = Neighbor(id, x, y + 1);
                    graph.links[id * 4 + 3] = Neighbor(id, x, y - 1);
                }
            if (share) map.PackGrid = graph;
        }

        int Closest(Vector2 p, bool requireClear = true)
        {
            var nodes = graph.nodes;
            int best = -1;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < nodes.Count; i++)
            {
                float d = (nodes[i] - p).sqrMagnitude;
                if (d < distance && (!requireClear || Clear(p, nodes[i]))) { distance = d; best = i; }
            }
            return best;
        }

        void FindRoute(Vector2 from, Vector2 target)
        {
            route.Clear();
            int start = Closest(from), end = Closest(target, false);
            if (start < 0 || end < 0) return;
            var nodes = graph.nodes;
            if (previous == null || previous.Length < nodes.Count) previous = new int[nodes.Count];
            System.Array.Fill(previous, -1, 0, nodes.Count);
            queue.Clear();
            previous[start] = start; queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                if (current == end) break;
                for (int i = current * 4; i < current * 4 + 4; i++)
                {
                    int neighbor = graph.links[i];
                    if (neighbor >= 0 && previous[neighbor] < 0) { previous[neighbor] = current; queue.Enqueue(neighbor); }
                }
            }
            if (previous[end] < 0) return;
            for (int i = end; i != start; i = previous[i]) route.Add(nodes[i]);
            route.Add(nodes[start]); route.Reverse();
        }

    }
}
