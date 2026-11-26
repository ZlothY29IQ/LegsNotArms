using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using LegsNotArms.Networking;
using LegsNotArms.Rigging;
using Photon.Realtime;
using Unity.Jobs;

namespace LegsNotArms;

[BepInPlugin(Constants.GUID, Constants.Name, Constants.Version)]
public class Plugin : BaseUnityPlugin
{
    private static   Plugin                      instance;
    private readonly Dictionary<VRRig, RigBones> leggyRigs = new();
    private          Harmony                     harmony;

    private NetworkManager networking;

    private void Start()
    {
        GorillaTagger.OnPlayerSpawned(OnPlayerSpawned);
        RefreshRigs();
    }

    private void OnEnable()
    {
        instance = this;

        harmony = new Harmony(Constants.GUID);
        harmony.Patch(
                AccessTools.Method(typeof(GorillaIKMgr), nameof(GorillaIKMgr.LateUpdate)),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterIKUpdate)));

        VRRigCache.OnPostInitialize += RefreshRigs;
        VRRigCache.OnRigActivated   += OnRigActivated;
        VRRigCache.OnRigDeactivated += OnRigDeactivated;

        if (!networking)
            networking = gameObject.AddComponent<NetworkManager>();

        networking.Init(this);

        RefreshRigs();
    }

    private void OnDisable()
    {
        harmony?.UnpatchSelf();
        instance = null;

        VRRigCache.OnPostInitialize -= RefreshRigs;
        VRRigCache.OnRigActivated   -= OnRigActivated;
        VRRigCache.OnRigDeactivated -= OnRigDeactivated;

        if (networking)
            networking.Close();

        foreach (RigBones bones in leggyRigs.Values)
            bones.Restore();

        leggyRigs.Clear();
    }

    private void OnPlayerSpawned()
    {
        if (!isActiveAndEnabled)
            return;

        RefreshRig(VRRig.LocalRig);
    }

    private void OnRigActivated(RigContainer container)
    {
        if (!container)
            return;

        RefreshRig(container.Rig);
    }

    private void OnRigDeactivated(RigContainer container)
    {
        if (!container)
            return;

        RestoreRig(container.Rig);
    }

    internal void RefreshRigs()
    {
        RefreshRig(VRRig.LocalRig);

        foreach (VRRig rig in VRRigCache.ActiveRigs)
            RefreshRig(rig);
    }

    internal void RefreshPlayer(Player player)
    {
        if (player == null || player.IsLocal)
            return;

        foreach (VRRig rig in VRRigCache.ActiveRigs)
        {
            if (!rig || rig.isLocal)
                continue;

            if (rig.Creator is not PunNetPlayer netPlayer ||
                netPlayer.PlayerRef != player)
                continue;

            RefreshRig(rig);

            return;
        }
    }

    private void RefreshRig(VRRig rig)
    {
        if (!rig)
            return;

        bool shouldApply = rig.isOfflineVRRig ||
                           NetworkManager.IsLeggyPerson(rig.Creator);

        if (!shouldApply)
        {
            RestoreRig(rig);

            return;
        }

        if (leggyRigs.TryGetValue(rig, out RigBones cachedBones))
        {
            cachedBones.Apply();

            return;
        }

        if (!RigBones.TryDidCanCreate(rig, out RigBones bones))
        {
            Logger.LogWarning($"Could not do the bones thingy for {rig.name}");

            return;
        }

        bones.Apply();
        leggyRigs.Add(rig, bones);
    }

    private void RestoreRig(VRRig rig)
    {
        if (!rig)
            return;

        if (!leggyRigs.TryGetValue(rig, out RigBones bones))
            return;

        bones.Restore();
        leggyRigs.Remove(rig);
    }

    private static void AfterIKUpdate(ref JobHandle ___jobXformHandle)
    {
        if (!instance || instance.leggyRigs.Count == 0)
            return;

        ___jobXformHandle.Complete();

        foreach (RigBones bones in instance.leggyRigs.Values)
            bones.AlignDaHandsPwettyPwease();
    }
}