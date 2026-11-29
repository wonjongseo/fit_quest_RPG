namespace FitQuest
{
    /// <summary>명시적으로 생성한 시뮬레이션 빌드에서만 가상 건강 데이터를 허용한다.</summary>
    public static class SimulationMode
    {
#if UNITY_EDITOR || FITQUEST_SIMULATION
        public const bool Enabled = true;
#else
        public const bool Enabled = false;
#endif
    }
}
