namespace RestartSquatPenalty
{
    public class PluginConfig
    {
        private bool _enabled = true;
        private int _totalSquatsCompleted;
        private int _squatsPerRestart = 2;
        private long _counterPeriodStartUtcTicks;
        private bool _hasFloatingCounterPosition;
        private float _floatingCounterPositionX;
        private float _floatingCounterPositionY;
        private float _floatingCounterPositionZ;
        private float _floatingCounterRotationX;
        private float _floatingCounterRotationY;
        private float _floatingCounterRotationZ;
        private float _floatingCounterRotationW = 1f;
        private bool _floatingCounterRotated180;

        public virtual bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; }
        }

        public virtual int TotalSquatsCompleted
        {
            get { return _totalSquatsCompleted; }
            set { _totalSquatsCompleted = value < 0 ? 0 : value; }
        }

        public virtual int SquatsPerRestart
        {
            get { return _squatsPerRestart; }
            set { _squatsPerRestart = value < 1 ? 1 : value > 20 ? 20 : value; }
        }

        public virtual long CounterPeriodStartUtcTicks
        {
            get { return _counterPeriodStartUtcTicks; }
            set { _counterPeriodStartUtcTicks = value < 0 ? 0 : value; }
        }

        public virtual bool HasFloatingCounterPosition
        {
            get { return _hasFloatingCounterPosition; }
            set { _hasFloatingCounterPosition = value; }
        }

        public virtual float FloatingCounterPositionX
        {
            get { return _floatingCounterPositionX; }
            set { _floatingCounterPositionX = value; }
        }

        public virtual float FloatingCounterPositionY
        {
            get { return _floatingCounterPositionY; }
            set { _floatingCounterPositionY = value; }
        }

        public virtual float FloatingCounterPositionZ
        {
            get { return _floatingCounterPositionZ; }
            set { _floatingCounterPositionZ = value; }
        }

        public virtual float FloatingCounterRotationX
        {
            get { return _floatingCounterRotationX; }
            set { _floatingCounterRotationX = value; }
        }

        public virtual float FloatingCounterRotationY
        {
            get { return _floatingCounterRotationY; }
            set { _floatingCounterRotationY = value; }
        }

        public virtual float FloatingCounterRotationZ
        {
            get { return _floatingCounterRotationZ; }
            set { _floatingCounterRotationZ = value; }
        }

        public virtual float FloatingCounterRotationW
        {
            get { return _floatingCounterRotationW; }
            set { _floatingCounterRotationW = value; }
        }

        public virtual bool FloatingCounterRotated180
        {
            get { return _floatingCounterRotated180; }
            set { _floatingCounterRotated180 = value; }
        }
    }
}

