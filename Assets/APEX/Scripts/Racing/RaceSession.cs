using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Apex.Core;
using Apex.Physics;

namespace Apex.Racing
{
    public enum RaceState { Intro, Countdown, Racing, Finished }

    /// <summary>Immutable result handed to progression/UI for awards.</summary>
    public struct RaceResult
    {
        public RaceMode Mode;
        public string TrackId;
        public int PlayerPosition;   // 1-based; 0 = DNF/eliminated
        public float TotalTime;
        public float BestLap;
        public int DriftPoints;
        public int NitroSecondsUsed;
        public int XpEarned;
        public int CreditsEarned;
        public bool ObjectiveMet;    // mode-specific success criterion
        public List<string> Standings; // ordered driver names, winner first
    }

    public sealed class RaceSession : MonoBehaviour
    {
        [SerializeField] private int gateCount = 24;
        [SerializeField] private float gateRadius = 7.5f;

        private TrackDefinition _track;
        private RaceMode _mode;
        private int _laps;
        private Vector3[] _gates;
        private readonly List<RaceParticipant> _participants = new List<RaceParticipant>();
        private float _raceTime;
        private float _eliminationTimer;
        private float _countdown;
        private const float CountdownSeconds = 3.2f;
        private int _eliminationInterval = 22; // seconds between eliminations
        private int _eliminationCount = 0;
        private float _modeTimer;            // timed modes
        private float _driftScore;
        private float _nitroSeconds;
        private bool _objectiveMet;
        private RaceState _state = RaceState.Intro;

        public RaceState State => _state;
        public float RaceTime => _raceTime;
        public TrackDefinition Track => _track;
        public RaceMode Mode => _mode;
        public IReadOnlyList<RaceParticipant> Participants => _participants;
        public float DriftScore => _driftScore;
        public float NitroSeconds => _nitroSeconds;
        public bool ObjectiveMet => _objectiveMet;
        public int EliminationInterval => _eliminationInterval;
        public float EliminationTimer => _eliminationTimer;
        public float ModeTimer => _modeTimer;

        private void Awake() => enabled = true;

        public void Setup(TrackDefinition track, RaceMode mode, int laps, Vector3[] gates)
        {
            _track = track;
            _mode = mode;
            _laps = Mathf.Max(1, laps);
            _gates = gates;
            _participants.Clear();
            _state = RaceState.Countdown;
            _countdown = CountdownSeconds;
            _raceTime = 0f;
            _eliminationTimer = _eliminationInterval;
            _eliminationCount = 0;
            _driftScore = 0f;
            _nitroSeconds = 0f;
            _objectiveMet = false;
            _modeTimer = mode == RaceMode.DriftChallenge ? 90f
                : mode == RaceMode.NitroChallenge ? 100f
                : mode == RaceMode.CheckpointRush ? 110f
                : 0f; // 0 = untimed lap race
        }

        public RaceParticipant AddParticipant(string id, string driverName, bool isPlayer, Transform transform, bool isBoss = false)
        {
            var p = new RaceParticipant(id, driverName, isPlayer, transform, isBoss);
            _participants.Add(p);
            return p;
        }

        private void Update()
        {
            switch (_state)
            {
                case RaceState.Countdown:
                    float prev = _countdown;
                    _countdown -= Time.deltaTime;
                    int prevInt = Mathf.CeilToInt(prev);
                    int curInt = Mathf.CeilToInt(_countdown);
                    if (curInt != prevInt && curInt > 0) EventBus.Publish(new RaceCountdownTick { Count = curInt });
                    if (_countdown <= 0f)
                    {
                        _state = RaceState.Racing;
                        EventBus.Publish(new RaceStarted { GridCount = _participants.Count });
                    }
                    break;

                case RaceState.Racing:
                    _raceTime += Time.deltaTime;
                    if (_modeTimer > 0f)
                    {
                        _modeTimer -= Time.deltaTime;
                        if (_modeTimer <= 0f) FinishRace(timeUp: true);
                    }
                    UpdateGates();
                    UpdateModeLogic();
                    break;
            }
        }

        private void UpdateGates()
        {
            if (_gates == null || _gates.Length == 0) return;
            foreach (var p in _participants)
            {
                if (p.Finished || p.Eliminated || p.Transform == null) continue;
                Vector3 pos = p.Transform.position;
                Vector3 target = _gates[p.NextGate];
                float d = (pos - target).sqrMagnitude;
                if (d < gateRadius * gateRadius)
                {
                    p.LastGateTime = _raceTime;
                    p.GatesPassed++;
                    p.NextGate++;
                    if (p.NextGate >= _gates.Length)
                    {
                        p.NextGate = 0;
                        p.Lap++;
                        float lapTime = _raceTime - p.LapStartTime;
                        p.LapStartTime = _raceTime;
                        p.LapTimes.Add(lapTime);
                        p.BestLap = p.BestLap <= 0f ? lapTime : Mathf.Min(p.BestLap, lapTime);
                        EventBus.Publish(new LapCompleted { VehicleId = p.Id, Lap = p.Lap, LapTime = lapTime });
                        if (p.Lap >= _laps) p.Finished = true;
                    }
                }
            }
            if (_participants.All(p => p.Finished || p.Eliminated)) FinishRace(timeUp: false);
        }

        private void UpdateModeLogic()
        {
            switch (_mode)
            {
                case RaceMode.Elimination:
                    _eliminationTimer -= Time.deltaTime;
                    if (_eliminationTimer <= 0f)
                    {
                        _eliminationTimer = _eliminationInterval;
                        EliminateLastPlace();
                    }
                    break;

                case RaceMode.DriftChallenge:
                    foreach (var p in _participants.Where(p => p.IsPlayer && p.Transform != null))
                    {
                        var vc = p.Transform.GetComponent<ApexVehicleController>();
                        if (vc != null && vc.IsDrifting && vc.SpeedKmh > 55f)
                            _driftScore += Time.deltaTime * (vc.SpeedKmh / 10f);
                    }
                    if (_driftScore >= 1500f) { _objectiveMet = true; FinishRace(timeUp: false); }
                    break;

                case RaceMode.NitroChallenge:
                    foreach (var p in _participants.Where(p => p.IsPlayer && p.Transform != null))
                    {
                        var vc = p.Transform.GetComponent<ApexVehicleController>();
                        if (vc != null && vc.Nitro.IsActive) _nitroSeconds += Time.deltaTime;
                    }
                    if (_nitroSeconds >= 12f) { _objectiveMet = true; FinishRace(timeUp: false); }
                    break;

                case RaceMode.CheckpointRush:
                    int gatesPassed = _participants.Where(p => p.IsPlayer).Sum(p => p.GatesPassed);
                    if (gatesPassed >= 34) { _objectiveMet = true; FinishRace(timeUp: false); }
                    break;
            }
        }

        private void EliminateLastPlace()
        {
            var active = _participants.Where(p => !p.Eliminated && !p.Finished).ToList();
            if (active.Count <= 3) { FinishRace(timeUp: false); return; } // final podium decides
            // Progress key: lap, gate, negative distance — lowest is eliminated.
            var last = active.OrderBy(p => p.Lap).ThenBy(p => p.NextGate)
                             .ThenByDescending(p => p.Transform != null ? (_gates[p.NextGate] - p.Transform.position).sqrMagnitude : 0f)
                             .First();
            last.Eliminated = true;
            _eliminationCount++;
        }

        private void FinishRace(bool timeUp)
        {
            if (_state == RaceState.Finished) return;
            _state = RaceState.Finished;

            var standings = _participants
                .OrderByDescending(p => p.Finished ? p.Lap : -1)
                .ThenByDescending(p => p.NextGate)
                .ThenBy(p => p.Transform != null && _gates != null ? (_gates[p.NextGate] - p.Transform.position).sqrMagnitude : 0f)
                .ToList();

            int position = standings.FindIndex(p => p.IsPlayer) + 1;
            if (position <= 0) position = 0;
            bool playerWon = position == 1 && !_participants.Any(p => p.IsPlayer && p.Eliminated);
            if (_mode == RaceMode.TimeTrial || _mode == RaceMode.CheckpointRush) _objectiveMet = true; // completion-based modes
            if (_mode == RaceMode.ClassicCircuit || _mode == RaceMode.Career || _mode == RaceMode.Sprint
                || _mode == RaceMode.Championship || _mode == RaceMode.RivalShowdown
                || _mode == RaceMode.FinalBoss || _mode == RaceMode.DailyChallenge
                || _mode == RaceMode.SpecialEvent || _mode == RaceMode.Elimination)
                _objectiveMet = playerWon;

            var names = standings.Select(p => p.DisplayName).ToList();
            float bestLap = standings.Where(p => p.IsPlayer).Select(p => p.BestLap).FirstOrDefault();
            int xp = 120 + (_objectiveMet ? 240 : 60) + (playerWon ? 140 : 0);
            int credits = (_track != null ? _track.creditReward : 4000) / Mathf.Max(1, position);
            if (!_objectiveMet) credits = Mathf.RoundToInt(credits * 0.35f);

            var result = new RaceResult
            {
                Mode = _mode,
                TrackId = _track != null ? _track.id : "unknown",
                PlayerPosition = position,
                TotalTime = _raceTime,
                BestLap = bestLap,
                DriftPoints = Mathf.RoundToInt(_driftScore),
                NitroSecondsUsed = Mathf.RoundToInt(_nitroSeconds),
                XpEarned = xp,
                CreditsEarned = credits,
                ObjectiveMet = _objectiveMet,
                Standings = names
            };
            EventBus.Publish(new RaceFinished { WinnerId = standings[0].DisplayName, PlayerPosition = position, WinningTime = _raceTime });
            LastResult = result;
        }

        public RaceResult LastResult { get; private set; }

        /// <summary>Positions, 1-based, players first ordering for HUD.</summary>
        public List<RaceParticipant> Standings()
        {
            return _participants
                .OrderByDescending(p => p.Finished ? p.Lap : -1)
                .ThenByDescending(p => p.NextGate)
                .ThenBy(p => p.Transform != null && _gates != null ? (_gates[p.NextGate] - p.Transform.position).sqrMagnitude : 0f)
                .ToList();
        }

        public int PlayerPosition()
        {
            var s = Standings();
            int idx = s.FindIndex(p => p.IsPlayer);
            return idx < 0 ? 0 : idx + 1;
        }
    }

    public sealed class RaceParticipant
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly bool IsPlayer;
        public readonly bool IsBoss;
        public Transform Transform { get; }
        public int Lap { get; set; }
        public int NextGate { get; set; }
        public int GatesPassed { get; set; }
        public bool Finished { get; set; }
        public bool Eliminated { get; set; }
        public float LapStartTime { get; set; }
        public float LastGateTime { get; set; }
        public float BestLap { get; set; }
        public readonly List<float> LapTimes = new List<float>();

        public RaceParticipant(string id, string displayName, bool isPlayer, Transform transform, bool isBoss)
        {
            Id = id; DisplayName = displayName; IsPlayer = isPlayer; Transform = transform; IsBoss = isBoss;
            Lap = 0; NextGate = 0; GatesPassed = 0; LapStartTime = 0f; LastGateTime = 0f; BestLap = 0f;
        }
    }
}
