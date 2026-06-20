using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using VRM;
using UniVRM10;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System.Diagnostics;
#endif

public class AvatarGravityController : MonoBehaviour
{
    [Header("Impact Settings")]
    [Tooltip("How much motion from window drag affects SpringBones")]
    public float impactMultiplier = 0.05f;

    [Header("Debug")]
    public bool showDebugForce = true;
    public Color debugColor = Color.cyan;

    private Vector2Int previousWindowPos;
    private Vector3 currentForce;

    private List<VRMSpringBone> springBones = new();
    private List<VRM10SpringBoneJoint> springBoneJoints = new();
    private Vrm10Instance vrm10Instance;
    private IntPtr unityHWND;

    void Start()
    {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        unityHWND = Process.GetCurrentProcess().MainWindowHandle;
        previousWindowPos = GetWindowPosition();
#endif
        springBones.AddRange(GetComponentsInChildren<VRMSpringBone>(true));
        springBoneJoints.AddRange(GetComponentsInChildren<VRM10SpringBoneJoint>(true));
        vrm10Instance = GetComponentInParent<Vrm10Instance>();
    }

    void Update()
    {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        Vector2Int currentWindowPos = GetWindowPosition();
        Vector2Int delta = currentWindowPos - previousWindowPos;
        currentForce = delta != Vector2Int.zero
            ? new Vector3(-delta.x, delta.y, 0).normalized * impactMultiplier
            : Vector3.zero;
        previousWindowPos = currentWindowPos;
#else
        currentForce = Vector3.zero;
#endif

        foreach (var spring in springBones)
            if (spring != null) spring.ExternalForce = currentForce;

        foreach (var joint in springBoneJoints)
        {
            if (joint == null) continue;
            joint.m_gravityDir = currentForce.normalized;
            joint.m_gravityPower = currentForce.magnitude;
            if (vrm10Instance != null && vrm10Instance.Runtime != null)
                vrm10Instance.Runtime.SpringBone.SetJointLevel(joint.transform, joint.Blittable);
        }
    }

    void OnDrawGizmos()
    {
        if (!showDebugForce) return;
        Gizmos.color = debugColor;
        Gizmos.DrawLine(transform.position, transform.position + currentForce);
        Gizmos.DrawSphere(transform.position + currentForce, 0.02f);
    }

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
    private Vector2Int GetWindowPosition()
    {
        GetWindowRect(unityHWND, out RECT rect);
        return new Vector2Int(rect.left, rect.top);
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left, top, right, bottom; }
#endif
}
