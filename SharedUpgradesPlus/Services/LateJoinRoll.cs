using System;

namespace SharedUpgradesPlus.Services
{
    public static class LateJoinRoll
    {
        // How many of the `gap` missing levels the joiner gets. `alreadyRolled` of
        // them were rolled on an earlier join and aren't rolled again. With no
        // chance involved (100%, or whole team mode) the whole gap goes through.
        public static int Levels(int gap, int alreadyRolled, bool rolls, Func<bool> roll)
        {
            if (gap <= 0) return 0;
            if (!rolls) return gap;

            int rollable = Math.Max(0, gap - Math.Max(0, alreadyRolled));
            int gained = 0;
            for (int i = 0; i < rollable; i++)
            {
                if (roll()) gained++;
            }
            return gained;
        }
    }
}
