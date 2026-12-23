namespace Beatitude.Gameplay.Input
{
    // Input System timestamps use realtimeSinceStartup. Ignore the sample buffered before
    // entry/resume and never extend its lifetime by polling it on another fixed step.
    public sealed class MotionFreshness
    {
        private double _after;
        public void Reset(double timestamp) => _after = timestamp;

        public bool Accept(double timestamp, double now) =>
            timestamp > _after && now - timestamp >= -.05 && now - timestamp <= .2;
    }
}
