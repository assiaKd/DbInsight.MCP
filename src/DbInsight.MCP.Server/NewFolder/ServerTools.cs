using ModelContextProtocol.Server;
using System.ComponentModel;

namespace DbInsight.MCP.Server.NewFolder
{
    [McpServerToolType]
    public static class ServerTools
    {
        [McpServerTool(Name = "get_server_info")]
        [Description("Returns information about the DbInsight MCP server.")]
        public static string GetServerInfo()
        {
            return "DbInsight.MCP v1.0 - SQL Server Intelligence";
        }

        [McpServerTool(Name = "ping")]
        [Description("Checks whether the MCP server is responding.")]
        public static string Ping(
        [Description("Message to send to the server")]
        string message)
        {
            return $"DbInsight.MCP received: {message}";
        }
    }
}
