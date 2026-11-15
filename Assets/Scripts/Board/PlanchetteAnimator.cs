using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlanchetteAnimator : MonoBehaviour
{
    private const float RepeatOffset = 0.01f;

    [SerializeField] private BoardView board;
    [SerializeField] private SessionController session;
    [SerializeField] private Transform pivot;
    [SerializeField] private float speed = 0.12f;
    [SerializeField] private float letterPause = 0.35f;
    [SerializeField] private float stopDuration = 0.15f;

    private readonly List<Waypoint> targets = new();
    private int targetIndex;
    private float remainingLetterPause;
    private float currentSpeed;
    private bool atWaypoint;

    private readonly struct Waypoint
    {
        public Vector3 Position { get; }
        public float Pause { get; }

        public Waypoint(Vector3 position, float pause)
        {
            Position = position;
            Pause = pause;
        }
    }

    public bool IsPlaying { get; private set; }
    public event Action Completed;

    private void OnEnable()
    {
        session.OnSessionReset += ResetAnimation;
        session.OnPhaseChanged += OnPhaseChanged;
    }

    private void OnDisable()
    {
        session.OnSessionReset -= ResetAnimation;
        session.OnPhaseChanged -= OnPhaseChanged;
    }

    private void Update() => Step(Time.unscaledDeltaTime, session.CanAdvanceStory, session.IsPaused);

    public bool Play(string boardText, bool stopBeforeTarget = false)
    {
        if (IsPlaying || string.IsNullOrWhiteSpace(boardText))
            return false;

        targets.Clear();
        string text = boardText.Trim().ToUpperInvariant();
        if (board.TryGetSymbol(text, out Vector3 exactPoint))
        {
            Vector3 target = stopBeforeTarget ? Vector3.MoveTowards(exactPoint, pivot.localPosition, 0.018f) : exactPoint;
            targets.Add(new Waypoint(target, letterPause));
        }
        else
        {
            char? previous = null;
            foreach (char letter in text)
            {
                if (char.IsWhiteSpace(letter))
                    continue;
                if (!board.TryGetSymbol(letter.ToString(), out Vector3 position))
                {
                    Debug.LogWarning($"Unknown board symbol '{letter}'.", this);
                    continue;
                }
                if (previous == letter)
                    targets.Add(new Waypoint(position - Vector3.forward * RepeatOffset, 0));
                targets.Add(new Waypoint(position, letterPause));
                previous = letter;
            }
        }

        if (targets.Count == 0)
            return false;

        targets.Add(new Waypoint(board.NeutralPosition, 0));
        targetIndex = 0;
        remainingLetterPause = 0;
        currentSpeed = 0;
        atWaypoint = false;
        IsPlaying = true;
        return true;
    }

    public bool Finish()
    {
        if (!IsPlaying)
            return false;

        pivot.localPosition = board.NeutralPosition;
        IsPlaying = false;
        currentSpeed = 0;
        Completed?.Invoke();
        return true;
    }

    public void ResetAnimation()
    {
        IsPlaying = false;
        targets.Clear();
        targetIndex = 0;
        remainingLetterPause = 0;
        currentSpeed = 0;
        atWaypoint = false;
        pivot.localPosition = board.NeutralPosition;
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase == GameState.Placement || phase == GameState.Menu)
            ResetAnimation();
    }

    private void Step(float deltaTime, bool playbackAllowed, bool hardPause)
    {
        if (!IsPlaying)
            return;

        if (hardPause)
        {
            currentSpeed = 0;
            return;
        }

        Waypoint target = targets[targetIndex];
        if (!playbackAllowed)
        {
            float oldSpeed = currentSpeed;
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0, speed * deltaTime / Mathf.Max(stopDuration, 0.001f));
            if (!atWaypoint && oldSpeed > 0)
            {
                float movingTime = Mathf.Min(deltaTime, oldSpeed * stopDuration / speed);
                pivot.localPosition = Vector3.MoveTowards(pivot.localPosition, target.Position,
                    (oldSpeed + currentSpeed) * 0.5f * movingTime);
            }
            return;
        }

        if (!atWaypoint)
        {
            currentSpeed = speed;
            pivot.localPosition = Vector3.MoveTowards(pivot.localPosition, target.Position, speed * deltaTime);
            if (pivot.localPosition != target.Position)
                return;

            atWaypoint = true;
            remainingLetterPause = target.Pause;
            currentSpeed = 0;
            if (target.Pause > 0)
                return;
        }

        remainingLetterPause -= deltaTime;
        if (remainingLetterPause > 0)
            return;

        if (++targetIndex == targets.Count)
            Finish();
        else
            atWaypoint = false;
    }
}
