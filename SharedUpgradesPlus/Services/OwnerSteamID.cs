namespace SharedUpgradesPlus.Services
{
    // #18: the host's PhysGrabber reads Strength/Throw/Range by steamID and throws
    // if it's still empty. Returns the id to set, null to leave it alone.
    public static class OwnerSteamID
    {
        public static string? ToForce(string? current, bool isMine, bool localTest, string? ownerUserId)
        {
            if (!string.IsNullOrEmpty(current) || isMine || localTest) return null;
            return string.IsNullOrEmpty(ownerUserId) ? null : ownerUserId;
        }
    }
}
