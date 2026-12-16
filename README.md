![Provident Foundations banner](https://samjones.azurewebsites.net/images/brand/provident-logo-dark.png)

# Provident Foundations NetDB Library

<div style="align:justify">
The Provident Foundations NetDB library supplies a lightweight, single-user RDBMS system for storing and organizing
local data.  The concept is the same as using a local MS Access database file, or a local SQLite file.  The difference
is that the database objects are built in, and for, .NET applications.  The core of the library is centered around
the .NET <a href="https://learn.microsoft.com/en-us/dotnet/api/system.data.datatable?view=net-11.0">System.Data.DataTable</a> and 
<a href="https://learn.microsoft.com/en-us/dotnet/api/system.data.dataset?view=net-11.0">System.Net.Dataset</a> classes.
        
The library supports a SQL language parsing and implementation engine, meaning SQL code can be used to create the 
database, modify tables and attributes, and perform basic SQL Query operations, such as SELECT, INSERT, UPDATE, 
DELETE, and others.  The SQL language dialect is unique to the NetDB implementation, however, it resembles ANSI SQL and 
Transaction-SQL very closely, with some PL/SQL support.  

The data types for columns can be specified using standard SQL names, however, natively, the data types are .NET 
types names, such as STRING for System.String, INTEGER for System.Int32, BOOLEAN for System.Boolean, etc. and these
directly correlate to the data types of the columns in the internal DataTable objects.  System.DateTime, System.DateOnly,
and Provident.Foundations.Time data types are also supported.  More complex data types will be added in the future.
</div>

# Provident Foundations NetDB Management Studio Application

The Provident Foundations NetDB Management Studio application is a Windows Forms application that provides a GUI 
interface for creating and managing NetDB databases.  The application allows users to create new databases, add 
tables, define columns and data types, and perform SQL queries against the database.  It also provides features for 
importing and exporting data, as well as generating reports based on the data stored in the database.

The UI is modeled on SQL Server Management Studio, and MS Access, with other additions.  

# WARNING #
This is an ALPHA version, which may have as yet unknown bugs.  Do not trust critical data storasge to the library
yet until the final release is prepared.
</div>
