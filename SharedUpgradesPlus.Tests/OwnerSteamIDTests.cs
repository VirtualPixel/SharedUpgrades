using SharedUpgradesPlus.Services;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class OwnerSteamIDTests
    {
        [Fact]
        public void ATeammatesSemibotWithNoSteamIDGetsItsOwners()
        {
            Assert.Equal("7656", OwnerSteamID.ToForce(null, isMine: false, localTest: false, ownerUserId: "7656"));
            Assert.Equal("7656", OwnerSteamID.ToForce("", isMine: false, localTest: false, ownerUserId: "7656"));
        }

        [Fact]
        public void ItsLeftAloneOtherwise()
        {
            Assert.Null(OwnerSteamID.ToForce("1111", isMine: false, localTest: false, ownerUserId: "7656"));
            Assert.Null(OwnerSteamID.ToForce(null, isMine: true, localTest: false, ownerUserId: "7656"));
            Assert.Null(OwnerSteamID.ToForce(null, isMine: false, localTest: true, ownerUserId: "7656"));
            Assert.Null(OwnerSteamID.ToForce(null, isMine: false, localTest: false, ownerUserId: ""));
        }
    }
}
