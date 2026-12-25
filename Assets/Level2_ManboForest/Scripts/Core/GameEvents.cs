using System;

namespace Level2ManboForest
{
    public static class GameEvents
    {
        public static event Action<int, int> OnPlayerHPChanged;
        public static event Action<float, float> OnCatEnergyChanged;
        public static event Action<int> OnFishCoinChanged;
        public static event Action<string, bool> OnEnemyKilled;
        public static event Action<string> OnLevelCleared;
        public static event Action<int, int, int> OnBossHPChanged; // current, max, phase

        public static void RaisePlayerHPChanged(int current, int max)
        {
            if (OnPlayerHPChanged != null) OnPlayerHPChanged(current, max);
        }

        public static void RaiseCatEnergyChanged(float current, float max)
        {
            if (OnCatEnergyChanged != null) OnCatEnergyChanged(current, max);
        }

        public static void RaiseFishCoinChanged(int totalCoins)
        {
            if (OnFishCoinChanged != null) OnFishCoinChanged(totalCoins);
        }

        public static void RaiseEnemyKilled(string enemyName, bool isTerrainKill)
        {
            if (OnEnemyKilled != null) OnEnemyKilled(enemyName, isTerrainKill);
        }

        public static void RaiseLevelCleared(string roomName)
        {
            if (OnLevelCleared != null) OnLevelCleared(roomName);
        }

        public static void RaiseBossHPChanged(int current, int max, int phase)
        {
            if (OnBossHPChanged != null) OnBossHPChanged(current, max, phase);
        }
    }
}
