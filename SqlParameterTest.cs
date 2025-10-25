using Microsoft.Data.SqlClient;
using System.Data;

public class SqlParameterTest
{
    private static readonly char[] _Letters = ['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z'];
    private static readonly Random _Random = new Random();
    private static readonly string _DBConnectionString = "Server=localhost\\SQLEXPRESS;Database=MyDatabase;Trusted_Connection=True;TrustServerCertificate=Yes;";

    public static void PopulateTheTable(int numRecords)
    {
        using (SqlConnection connection = new SqlConnection(_DBConnectionString))
        {
            using (SqlCommand command = new SqlCommand("INSERT INTO THE_TABLE (TEXT1,TEXT2,TEXT3,TEXT4) VALUES (@TEXT1,@TEXT2,@TEXT3,@TEXT4)", connection))
            {
                command.Parameters.AddWithValue("@TEXT1", SqlDbType.VarChar);
                command.Parameters.AddWithValue("@TEXT2", SqlDbType.VarChar);
                command.Parameters.AddWithValue("@TEXT3", SqlDbType.VarChar);
                command.Parameters.AddWithValue("@TEXT4", SqlDbType.VarChar);

                for (int i = 0; i < numRecords; i++)
                {
                    command.Parameters["@TEXT1"].Value = _GetRandomUppercaseString20Chars();
                    command.Parameters["@TEXT2"].Value = _GetRandomUppercaseString20Chars();
                    command.Parameters["@TEXT3"].Value = _GetRandomUppercaseString20Chars();
                    command.Parameters["@TEXT4"].Value = _GetRandomUppercaseString20Chars();
                    connection.Open();
                    command.ExecuteNonQuery();
                    connection.Close();
                }
            }
        }
    }

    public static void RunTest(int numRuns, out int numTableRecords, out double implicitAverage, out double explicitAverage)
    {
        System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();
        Random random = new Random();
        SqlDataReader reader;
        List<List<string>> queryValues = [];
        double implicitTestDuration, explicitTestDuration;
        numTableRecords = -1;

        using (SqlConnection connection = new SqlConnection(_DBConnectionString))
        {
            // GET RANDOM RECORDS TO QUERY WITH
            using (SqlCommand command = new SqlCommand("SELECT COUNT(ID) AS NUM_RECORDS FROM THE_TABLE", connection))
            {
                connection.Open();
                using (reader = command.ExecuteReader(CommandBehavior.SingleResult))
                    if (reader.Read())
                        numTableRecords = Convert.ToInt32(reader["NUM_RECORDS"]);
                connection.Close();
            }

            using (SqlCommand command = new SqlCommand("SELECT TEXT1, TEXT2, TEXT3, TEXT4 FROM THE_TABLE WHERE ID=@ID", connection))
            {
                command.Parameters.Add("@ID", SqlDbType.Int);
                for (int run = 0; run < numRuns; run++)
                {
                    command.Parameters["@ID"].Value = random.Next(1, numTableRecords); // RANDOM RECORD ID WITHIN RANGE, ID IS INTEGER IDENTITY COLUMN
                    connection.Open();
                    using (reader = command.ExecuteReader(CommandBehavior.SingleRow))
                        if (reader.Read())
                            queryValues.Add([
                                Convert.ToString(reader["TEXT1"]) ?? "",
                                Convert.ToString(reader["TEXT2"]) ?? "",
                                Convert.ToString(reader["TEXT3"]) ?? "",
                                Convert.ToString(reader["TEXT4"]) ?? ""]);

                    connection.Close();
                }
            }

            // TEST IMPLICIT DBTYPE
            using (SqlCommand command = new SqlCommand("SELECT ID FROM THE_TABLE WHERE TEXT1 LIKE @TEXT1 AND TEXT2 LIKE @TEXT2 AND TEXT3 LIKE @TEXT3 AND TEXT4 LIKE @TEXT4 OPTION (RECOMPILE)", connection))
            {
                command.Parameters.AddWithValue("@TEXT1", "");
                command.Parameters.AddWithValue("@TEXT2", "");
                command.Parameters.AddWithValue("@TEXT3", "");
                command.Parameters.AddWithValue("@TEXT4", "");

                GC.Collect();
                stopwatch.Restart();
                for (int id, run = 0; run < numRuns; run++)
                {
                    command.Parameters["@TEXT1"].Value = queryValues[run][0];
                    command.Parameters["@TEXT2"].Value = queryValues[run][1];
                    command.Parameters["@TEXT3"].Value = queryValues[run][2];
                    command.Parameters["@TEXT4"].Value = queryValues[run][3];
                    connection.Open();
                    using (reader = command.ExecuteReader(CommandBehavior.SingleResult))
                        if (reader.Read())
                            id = Convert.ToInt32(reader["ID"]);

                    connection.Close();
                }
                stopwatch.Stop();
                implicitTestDuration = Convert.ToDouble(stopwatch.ElapsedMilliseconds) / Convert.ToDouble(numRuns);
            }

            // TEST EXPLICIT DBTYPE
            using (SqlCommand command = new SqlCommand("SELECT ID FROM THE_TABLE WHERE TEXT1 LIKE @TEXT1 AND TEXT2 LIKE @TEXT2 AND TEXT3 LIKE @TEXT3 AND TEXT4 LIKE @TEXT4 OPTION (RECOMPILE)", connection))
            {
                command.Parameters.Add("@TEXT1", SqlDbType.VarChar);
                command.Parameters.Add("@TEXT2", SqlDbType.VarChar);
                command.Parameters.Add("@TEXT3", SqlDbType.VarChar);
                command.Parameters.Add("@TEXT4", SqlDbType.VarChar);

                GC.Collect();
                stopwatch.Restart();
                for (int id, run = 0; run < numRuns; run++)
                {
                    command.Parameters["@TEXT1"].Value = queryValues[run][0];
                    command.Parameters["@TEXT2"].Value = queryValues[run][1];
                    command.Parameters["@TEXT3"].Value = queryValues[run][2];
                    command.Parameters["@TEXT4"].Value = queryValues[run][3];
                    connection.Open();
                    using (reader = command.ExecuteReader(CommandBehavior.SingleResult))
                        if (reader.Read())
                            id = Convert.ToInt32(reader["ID"]);

                    connection.Close();
                }
                stopwatch.Stop();
                explicitTestDuration = Convert.ToDouble(stopwatch.ElapsedMilliseconds) / Convert.ToDouble(numRuns);
            }
        }

        implicitAverage = implicitTestDuration / Convert.ToDouble(numRuns);
        explicitAverage = explicitTestDuration / Convert.ToDouble(numRuns);
    }

    private static string _GetRandomUppercaseString20Chars()
    {
        char[] randomChars = new char[20];
        for (int i = 0; i < 20; i++)
            randomChars[i] = _Letters[_Random.Next(0, 26)];
        return new string(randomChars);
    }
}