using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;

namespace LegsNotArms.Networking;

public sealed class NetworkManager : MonoBehaviourPunCallbacks
{
    private Plugin plugin;

    internal void Init(Plugin instance)
    {
        plugin  = instance;
        enabled = true;

        PostProperties();
    }

    internal void Close()
    {
        if (PhotonNetwork.LocalPlayer != null)
            PhotonNetwork.LocalPlayer.SetCustomProperties(
                    new Hashtable
                    {
                            { Constants.Name, null },
                    });

        enabled = false;
        plugin  = null;
    }

    public override void OnConnectedToMaster() => PostProperties();

    public override void OnJoinedRoom()
    {
        PostProperties();

        plugin?.RefreshRigs();
    }

    public override void OnPlayerPropertiesUpdate(
            Player    targetPlayer,
            Hashtable changedProps)
    {
        if (targetPlayer == null || targetPlayer.IsLocal)
            return;

        if (!changedProps.ContainsKey(Constants.Name))
            return;

        plugin?.RefreshPlayer(targetPlayer);
    }

    private static void PostProperties()
    {
        if (PhotonNetwork.LocalPlayer == null)
            return;

        PhotonNetwork.LocalPlayer.SetCustomProperties(
                new Hashtable
                {
                        { Constants.Name, Constants.Version },
                });
    }

    public static bool IsLeggyPerson(NetPlayer player)
    {
        if (player is not PunNetPlayer punPlayer)
            return false;

        Player photonPlayer = punPlayer.PlayerRef;

        if (photonPlayer == null)
            return false;

        if (!photonPlayer.CustomProperties.TryGetValue(
                    Constants.Name, out object value))
            return false;

        return value is string version &&
               !string.IsNullOrEmpty(version);
    }
}