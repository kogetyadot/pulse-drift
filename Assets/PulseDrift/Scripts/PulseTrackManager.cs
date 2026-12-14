using System.Collections.Generic;
using UnityEngine;

namespace PulseDrift
{
    public enum ObstacleKind
    {
        Pillar,
        JumpBar,
        Sweeper
    }

    public class PulseObstacle
    {
        public GameObject Root;
        public ObstacleKind Kind;
        public Vector3 HalfExtents;
        public float BaseX;
        public float SweepAmp;
        public float SweepSpeed;
        public float SweepPhase;
        public bool Grazed;
        public bool Smashed;
        public float CenterY;
    }

    public class PulseOrb
    {
        public GameObject Root;
        public bool Collected;
    }

    /// <summary>
    /// Procedural infinite neon corridor: recycled glossy grid floor segments, glowing cyber arches,
    /// diverse readable hazards, and guiding golden orb arcs.
    /// </summary>
    public class PulseTrackManager : MonoBehaviour
    {
        public const float TrackWidth = 10.5f;
        public const float LaneOffset = 3.1f;
        public const float SegmentLength = 24f;
        private const int SegmentCount = 13;

        private readonly List<Transform> _segments = new List<Transform>();
        private readonly List<Renderer> _archRenderers = new List<Renderer>();
        private readonly List<PulseObstacle> _obstacles = new List<PulseObstacle>();
        private readonly List<PulseOrb> _orbs = new List<PulseOrb>();

        private Material _trackMat;
        private Material _railMat;
        private Material _archMat;
        private Material _pillarMat;
        private Material _jumpBarMat;
        private Material _sweeperMat;
        private Material _orbMat;

        private float _nextSpawnZ = 48f;
        private int _patternCounter;
        private float _scrollAccumulator;

        public IReadOnlyList<PulseObstacle> Obstacles => _obstacles;
        public IReadOnlyList<PulseOrb> Orbs => _orbs;

        private void Awake()
        {
            BuildMaterials();
            BuildInitialSegments();
        }

        private void BuildMaterials()
        {
            _trackMat = PulseDriftPalette.CreateTrackMaterial();
            _railMat = PulseDriftPalette.CreateEmissiveMat("RailMat", PulseDriftPalette.NeonCyan, PulseDriftPalette.NeonCyan, 2.8f);
            _archMat = PulseDriftPalette.CreateEmissiveMat("ArchMat", PulseDriftPalette.NeonCyan, PulseDriftPalette.NeonCyan, 2.4f);
            _pillarMat = PulseDriftPalette.CreateEmissiveMat("PillarMat", PulseDriftPalette.NeonMagenta * 0.35f, PulseDriftPalette.NeonMagenta, 1.85f, 0.92f, 0.25f);
            _jumpBarMat = PulseDriftPalette.CreateEmissiveMat("JumpBarMat", PulseDriftPalette.NeonOrange * 0.35f, PulseDriftPalette.NeonOrange, 2.0f, 0.92f, 0.25f);
            _sweeperMat = PulseDriftPalette.CreateEmissiveMat("SweeperMat", PulseDriftPalette.NeonPurple * 0.35f, PulseDriftPalette.NeonMagenta, 2.1f, 0.92f, 0.35f);
            _orbMat = PulseDriftPalette.CreateEmissiveMat("OrbMat", PulseDriftPalette.NeonGold * 0.6f, PulseDriftPalette.NeonGold, 2.3f, 0.95f, 0.5f);
        }

        private void BuildInitialSegments()
        {
            for (int i = 0; i < SegmentCount; i++)
            {
                var seg = CreateSegment(i * SegmentLength - SegmentLength);
                _segments.Add(seg);
            }
        }

        private Transform CreateSegment(float zPos)
        {
            var root = new GameObject("TrackSegment").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(0f, 0f, zPos);

            // Glossy grid road deck
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Deck";
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(root, false);
            floor.transform.localPosition = new Vector3(0f, -0.5f, SegmentLength * 0.5f);
            floor.transform.localScale = new Vector3(TrackWidth, 1f, SegmentLength);
            var floorRend = floor.GetComponent<Renderer>();
            floorRend.sharedMaterial = _trackMat;

            // Left & Right Neon Side Rails
            for (int side = -1; side <= 1; side += 2)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = side < 0 ? "RailL" : "RailR";
                Destroy(rail.GetComponent<Collider>());
                rail.transform.SetParent(root, false);
                rail.transform.localPosition = new Vector3(side * (TrackWidth * 0.5f + 0.18f), 0.28f, SegmentLength * 0.5f);
                rail.transform.localScale = new Vector3(0.28f, 0.56f, SegmentLength);
                rail.GetComponent<Renderer>().sharedMaterial = _railMat;
            }

            // Neon Cyber Arch framing the corridor
            var archGroup = new GameObject("NeonArch").transform;
            archGroup.SetParent(root, false);
            archGroup.localPosition = new Vector3(0f, 0f, SegmentLength * 0.5f);

            float archHalfW = TrackWidth * 0.5f + 1.35f;
            float archH = 7.2f;

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(leg.GetComponent<Collider>());
                leg.transform.SetParent(archGroup, false);
                leg.transform.localPosition = new Vector3(side * archHalfW, archH * 0.5f, 0f);
                leg.transform.localRotation = Quaternion.Euler(0f, 0f, side * 12f);
                leg.transform.localScale = new Vector3(0.32f, archH, 0.45f);
                var r = leg.GetComponent<Renderer>();
                r.sharedMaterial = _archMat;
                _archRenderers.Add(r);
            }

            var topBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(topBar.GetComponent<Collider>());
            topBar.transform.SetParent(archGroup, false);
            topBar.transform.localPosition = new Vector3(0f, archH - 0.1f, 0f);
            topBar.transform.localScale = new Vector3(archHalfW * 1.76f, 0.3f, 0.45f);
            var topR = topBar.GetComponent<Renderer>();
            topR.sharedMaterial = _archMat;
            _archRenderers.Add(topR);

            return root;
        }

        public void ResetTrack(bool spawnGameplayHazards)
        {
            for (int i = 0; i < _obstacles.Count; i++)
            {
                if (_obstacles[i].Root != null)
                    Destroy(_obstacles[i].Root);
            }
            _obstacles.Clear();

            for (int i = 0; i < _orbs.Count; i++)
            {
                if (_orbs[i].Root != null)
                    Destroy(_orbs[i].Root);
            }
            _orbs.Clear();

            _patternCounter = 0;
            _nextSpawnZ = 52f;

            if (spawnGameplayHazards)
            {
                PrepopulatePatterns(0);
            }
        }

        public void TickTrack(float speed, float dt, bool spawnHazards, int zoneIndex, bool overdrive)
        {
            float dz = speed * dt;
            _scrollAccumulator += dz;

            // Dynamic zone accent tinting on arches & rails
            Color accent = GetZoneColor(zoneIndex, overdrive);
            _archMat.SetColor("_EmissionColor", accent * (overdrive ? 3.2f : 2.2f));
            _railMat.SetColor("_EmissionColor", accent * (overdrive ? 3.4f : 2.5f));
            _trackMat.SetColor("_EmissionColor", accent * (overdrive ? 1.45f : 1.05f));

            // Scroll and recycle track segments
            float maxZ = float.MinValue;
            for (int i = 0; i < _segments.Count; i++)
            {
                var p = _segments[i].position;
                p.z -= dz;
                _segments[i].position = p;
                if (p.z > maxZ) maxZ = p.z;
            }

            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i].position.z < -SegmentLength * 1.5f)
                {
                    maxZ += SegmentLength;
                    var p = _segments[i].position;
                    p.z = maxZ;
                    _segments[i].position = p;
                }
            }

            // Scroll obstacles
            for (int i = _obstacles.Count - 1; i >= 0; i--)
            {
                var ob = _obstacles[i];
                if (ob.Root == null)
                {
                    _obstacles.RemoveAt(i);
                    continue;
                }

                var pos = ob.Root.transform.position;
                pos.z -= dz;

                if (ob.Kind == ObstacleKind.Sweeper && !ob.Smashed)
                {
                    pos.x = ob.BaseX + Mathf.Sin(Time.time * ob.SweepSpeed + ob.SweepPhase) * ob.SweepAmp;
                }

                ob.Root.transform.position = pos;

                if (pos.z < -18f)
                {
                    Destroy(ob.Root);
                    _obstacles.RemoveAt(i);
                }
            }

            // Scroll & spin orbs
            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                var orb = _orbs[i];
                if (orb.Root == null)
                {
                    _orbs.RemoveAt(i);
                    continue;
                }

                var pos = orb.Root.transform.position;
                pos.z -= dz;
                orb.Root.transform.position = pos;
                orb.Root.transform.Rotate(0f, 190f * dt, 45f * dt, Space.Self);

                if (pos.z < -14f)
                {
                    Destroy(orb.Root);
                    _orbs.RemoveAt(i);
                }
            }

            if (spawnHazards)
            {
                _nextSpawnZ -= dz;
                PrepopulatePatterns(zoneIndex);
            }
        }

        private void PrepopulatePatterns(int zoneIndex)
        {
            while (_nextSpawnZ < 240f)
            {
                SpawnPattern(_nextSpawnZ, zoneIndex);
                float spacing = Mathf.Lerp(26f, 18.5f, Mathf.Clamp01(zoneIndex / 3f));
                _nextSpawnZ += spacing;
            }
        }

        private void SpawnPattern(float z, int zoneIndex)
        {
            _patternCounter++;

            // First 2 patterns are welcoming & teach near-miss + orbs naturally
            int patternType;
            if (_patternCounter <= 2)
                patternType = _patternCounter == 1 ? 0 : 2;
            else
                patternType = Random.Range(0, zoneIndex >= 1 ? 5 : 4);

            switch (patternType)
            {
                case 0: // Center or side pillar + inviting orb line right beside it (teaches graze!)
                {
                    int lane = Random.Range(-1, 2);
                    SpawnPillar(lane * LaneOffset, z, 1.55f, 4.4f);
                    int orbLane = lane == 0 ? (Random.value > 0.5f ? 1 : -1) : 0;
                    SpawnOrbLine(orbLane * LaneOffset, 0.9f, z - 6f, 4, 3.2f);
                    break;
                }
                case 1: // Double Gate (2 pillars leaving 1 open lane) + orbs down the gap
                {
                    int openLane = Random.Range(-1, 2);
                    for (int l = -1; l <= 1; l++)
                    {
                        if (l == openLane) continue;
                        SpawnPillar(l * LaneOffset, z, 1.85f, 4.8f);
                    }
                    SpawnOrbLine(openLane * LaneOffset, 0.95f, z - 5f, 4, 3.2f);
                    break;
                }
                case 2: // Low Jump Laser Bar across the whole track + high jump orb arc!
                {
                    SpawnJumpBar(0f, z, TrackWidth - 0.8f, 1.15f);
                    int arcLane = Random.Range(-1, 2);
                    SpawnOrbArc(arcLane * LaneOffset, z, 3);
                    break;
                }
                case 3: // Slalom staggered pillars (high graze chain potential!)
                {
                    int side = Random.value > 0.5f ? 1 : -1;
                    SpawnPillar(side * LaneOffset * 0.9f, z, 1.65f, 4.5f);
                    SpawnPillar(-side * LaneOffset * 0.9f, z + 10.5f, 1.65f, 4.5f);
                    SpawnOrbLine(0f, 0.9f, z - 3f, 5, 3.6f);
                    _nextSpawnZ += 9f;
                    break;
                }
                default: // Moving Sweeper Monolith (Zone 2+)
                {
                    SpawnSweeper(z, zoneIndex);
                    SpawnOrbLine(0f, 1.0f, z - 6f, 3, 3.5f);
                    break;
                }
            }
        }

        private void SpawnPillar(float x, float z, float width, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "NeonPillar";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, height * 0.5f, z);
            go.transform.localScale = new Vector3(width, height, 1.5f);
            go.GetComponent<Renderer>().sharedMaterial = _pillarMat;

            _obstacles.Add(new PulseObstacle
            {
                Root = go,
                Kind = ObstacleKind.Pillar,
                HalfExtents = new Vector3(width * 0.5f, height * 0.5f, 0.75f),
                CenterY = height * 0.5f,
                BaseX = x
            });
        }

        private void SpawnJumpBar(float x, float z, float width, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "JumpBar";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, height * 0.5f, z);
            go.transform.localScale = new Vector3(width, height, 1.0f);
            go.GetComponent<Renderer>().sharedMaterial = _jumpBarMat;

            _obstacles.Add(new PulseObstacle
            {
                Root = go,
                Kind = ObstacleKind.JumpBar,
                HalfExtents = new Vector3(width * 0.5f, height * 0.5f, 0.5f),
                CenterY = height * 0.5f,
                BaseX = x
            });
        }

        private void SpawnSweeper(float z, int zoneIndex)
        {
            float width = 2.0f;
            float height = 4.2f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "SweeperWall";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, height * 0.5f, z);
            go.transform.localScale = new Vector3(width, height, 1.4f);
            go.GetComponent<Renderer>().sharedMaterial = _sweeperMat;

            _obstacles.Add(new PulseObstacle
            {
                Root = go,
                Kind = ObstacleKind.Sweeper,
                HalfExtents = new Vector3(width * 0.5f, height * 0.5f, 0.7f),
                CenterY = height * 0.5f,
                BaseX = 0f,
                SweepAmp = LaneOffset * 1.15f,
                SweepSpeed = 2.0f + zoneIndex * 0.35f,
                SweepPhase = Random.Range(0f, Mathf.PI * 2f)
            });
        }

        private void SpawnOrbLine(float x, float y, float startZ, int count, float stepZ)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnOrb(new Vector3(x, y, startZ + i * stepZ));
            }
        }

        private void SpawnOrbArc(float x, float centerZ, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                float z = centerZ + (t - 0.5f) * 6.5f;
                float y = 2.15f + Mathf.Sin(t * Mathf.PI) * 1.15f;
                SpawnOrb(new Vector3(x, y, z));
            }
        }

        private void SpawnOrb(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "EnergyOrb";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.62f;
            go.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            go.GetComponent<Renderer>().sharedMaterial = _orbMat;

            _orbs.Add(new PulseOrb { Root = go, Collected = false });
        }

        public static Color GetZoneColor(int zoneIndex, bool overdrive)
        {
            if (overdrive)
            {
                float h = Mathf.Repeat(Time.time * 0.65f, 1f);
                return Color.HSVToRGB(h, 0.92f, 1f);
            }

            switch (zoneIndex)
            {
                case 0: return PulseDriftPalette.NeonCyan;
                case 1: return PulseDriftPalette.NeonPurple;
                case 2: return PulseDriftPalette.NeonMagenta;
                default: return PulseDriftPalette.NeonGold;
            }
        }
    }
}
