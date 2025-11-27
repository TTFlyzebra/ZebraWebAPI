using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using System.Text.RegularExpressions;

namespace ZebraWebAPI.Data
{
    public static class DatabaseInitializer
    {
        /// <summary>
        /// 确保数据库存在，如果不存在则创建
        /// </summary>
        public static void EnsureDatabaseExists(string connectionString, ILogger? logger = null)
        {
            try
            {
                // 从连接字符串中提取数据库名称
                var databaseName = ExtractDatabaseName(connectionString);
                if (string.IsNullOrEmpty(databaseName))
                {
                    logger?.LogWarning("无法从连接字符串中提取数据库名称");
                    return;
                }

                logger?.LogInformation($"提取到数据库名称: {databaseName}");

                // 创建不包含数据库名称的连接字符串（用于连接到 MySQL 服务器）
                var serverConnectionString = RemoveDatabaseFromConnectionString(connectionString);
                logger?.LogInformation($"服务器连接字符串: {MaskPassword(serverConnectionString)}");

                using var connection = new MySqlConnection(serverConnectionString);
                logger?.LogInformation("正在尝试连接到 MySQL 服务器...");
                connection.Open();
                logger?.LogInformation("成功连接到 MySQL 服务器");

                // 验证数据库名称只包含安全字符（字母、数字、下划线、连字符）
                if (!Regex.IsMatch(databaseName, @"^[a-zA-Z0-9_-]+$"))
                {
                    throw new ArgumentException($"数据库名称 '{databaseName}' 包含非法字符");
                }

                // 检查数据库是否存在（使用参数化查询）
                var checkDbCommand = new MySqlCommand(
                    "SELECT SCHEMA_NAME FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = @dbName",
                    connection);
                checkDbCommand.Parameters.AddWithValue("@dbName", databaseName);

                var exists = checkDbCommand.ExecuteScalar() != null;

                if (!exists)
                {
                    logger?.LogInformation($"数据库 '{databaseName}' 不存在，正在创建...");
                    
                    // 创建数据库（使用反引号转义数据库名称）
                    var escapedDbName = $"`{databaseName.Replace("`", "``")}`";
                    var createDbCommand = new MySqlCommand(
                        $"CREATE DATABASE IF NOT EXISTS {escapedDbName} CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci",
                        connection);
                    createDbCommand.ExecuteNonQuery();
                    
                    logger?.LogInformation($"数据库 '{databaseName}' 创建成功");
                }
                else
                {
                    logger?.LogInformation($"数据库 '{databaseName}' 已存在");
                }
            }
            catch (MySqlConnector.MySqlException mysqlEx)
            {
                logger?.LogError(mysqlEx, $"MySQL 连接错误: {mysqlEx.Message}");
                logger?.LogError("无法连接到 MySQL 服务器。请检查：");
                logger?.LogError("1. MySQL 服务器是否正在运行");
                logger?.LogError("2. 服务器地址、端口是否正确");
                logger?.LogError("3. 用户名和密码是否正确");
                logger?.LogError("4. 防火墙是否允许连接");
                logger?.LogError("5. MySQL 是否允许远程连接");
                throw;
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "创建数据库时发生错误");
                throw;
            }
        }

        /// <summary>
        /// 隐藏连接字符串中的密码（用于日志输出）
        /// </summary>
        private static string MaskPassword(string connectionString)
        {
            return Regex.Replace(connectionString, @"[Pp]assword=[^;]+", "Password=***", RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// 从连接字符串中提取数据库名称
        /// </summary>
        private static string? ExtractDatabaseName(string connectionString)
        {
            var match = Regex.Match(connectionString, @"[Dd]atabase=([^;]+)");
            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }
            return null;
        }

        /// <summary>
        /// 从连接字符串中移除数据库名称
        /// </summary>
        private static string RemoveDatabaseFromConnectionString(string connectionString)
        {
            return Regex.Replace(connectionString, @"[Dd]atabase=[^;]+;?", "", RegexOptions.IgnoreCase).TrimEnd(';');
        }
    }
}

