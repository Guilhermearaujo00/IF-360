using UnityEditor;
using UnityEngine;

/// <summary>
/// Compatibility initializer for the previous stdio-based MCP setup.
///
/// All MCP clients in this environment now use the HTTP Local bridge at
/// http://127.0.0.1:8080/mcp, so this initializer must not pin the Editor
/// into stdio mode (McpCiBoot.StartStdioForCi) on domain reload.
/// </summary>
[InitializeOnLoad]
public static class AutoStartMcpBridge
{
    static AutoStartMcpBridge()
    {
        EditorApplication.delayCall += LogHttpTransportActive;
    }

    private static void LogHttpTransportActive()
    {
        Debug.Log("[MCP] HTTP Local transport configured; stdio auto-start disabled.");
    }
}
