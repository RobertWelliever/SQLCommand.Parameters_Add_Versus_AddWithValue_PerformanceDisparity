# SQLCommand.Parameters_Add_Versus_AddWithValue_PerformanceDisparity
SQL Server, ASP.NET Core, C#,  SqlParameter.Parameters => Illustrates performance degradation when adding an SqlParameter to SqlCommand without explicitly declaring the enclosed datatype.

When querying SQL Server from ASP.NET Core using the Microsoft.Data.SqlClient, if an SqlParameter is added to an SqlCommand without explicitly setting the containing type, then the query will perform slowly.

This means that using:
```C#
	mySqlCommand.Parameters.AddWithValue("@TEXT1", "A Value");
```
is markedly slower than using:
```C#
	mySqlCommand.Parameters.Add("@TEXT1", SqlDbType.VarChar);
	mySqlCommand.Parameters["@TEXT1"].Value = "A Value";
```

I am unsure why this is the case. A partial theory is that the underlying code is type checking using the SqlDbType enumeration ordering, and VarChar is 23rd on that list. However, that would only explain a small part of the extra behavior because the amount of implicit casting is bound small. So while Parameters.AddWithValue is not good, explicit declaration of the DqlDbType by using Parameters.Add is good. Here is a graph showing rapidly increasing latency for type checking versus explicit declaration:
<br/>
<br/>
![alt text](https://github.com/RobertWelliever/SQLCommand.Parameters_Add_Versus_AddWithValue_PerformanceDisparity/blob/main/GRAPH.png?raw=true)

The test I used to produce the previous graph follows:

  1.  Create a database in SQL Server and run script THE_TABLE_CREATE.sql to generate the test table.
  2.  Add C# file SqlParameterTest.cs to an ASP.NET Core project.
  3.  Call SqlParameterTest.PopulateTheTable to populate the table, e.g.:<br/>
```C#
		int numRecordsCreate = 5000;
		SqlParameterTest.PopulateTheTable(numRecordsCreate);
```
  4.  Call SqlParameterTest.RunTest to run the test, e.g.:<br/>
```C#
		int numTestRuns = 10;
		SqlParameterTest.RunTest(numTestRuns, out int numTableRecords, out double implicitAverage, out double explicitAverage);
		System.Diagnostics.Debug.WriteLine("Implicit Average: " + implicitAverage + ", Explicit Average: " + explicitAverage);
```
<br/>Essentially, a DB table with four VARCHAR(20) fields is populated with random 20 character strings. Then, a random selection of those records are queried for using explict and implicit types within SqlParameter. Results are returned using the average run time per method used.

<br/>Test Stack Used:
<br/>Microsoft.Data.SqlClient 6.1.1
<br/>Microsoft SQL Server Express (64-bit) 16.0.1000.6
<br/>Microsoft Visual Studio Community 2022 (64-bit) 17.11.5

