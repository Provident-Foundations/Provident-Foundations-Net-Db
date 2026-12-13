namespace NetDb.Example.Cli;

internal static class DatabaseGenerationScript
{
    public static string SQL =
    """
    CREATE TABLE [Genders] 
    (
    	[Id] 			INT IDENTITY NOT NULL,
    	[EnglishName] 	STRING 	NOT NULL,
    	[IsMale] 		BIT 	NOT NULL DEFAULT 1,
    	[IsFemale] 		BIT 	NOT NULL DEFAULT 0,
    	[Deleted] 		BIT 	NOT NULL DEFAULT 0,
    	CONSTRAINT [PK_Genders] PRIMARY KEY ([Id])
    );
    INSERT INTO Genders (EnglishName, IsMale, IsFemale, Deleted ) VALUES ('Male', true,false, false);
    INSERT INTO Genders (EnglishName, IsMale, IsFemale, Deleted ) VALUES ('Female', false,true, false);

    CREATE INDEX [IX_Genders_Id] ON [Genders] ([Id]);

    CREATE TABLE [Persons] 
    (
            [Id] INT IDENTITY NOT NULL,
            [Title] STRING NULL,
            [Prefix] STRING NULL,
            [FirstName] STRING NOT NULL,
            [MiddleName] STRING NULL,
            [LastName] STRING NOT NULL,
            [FamilyName] STRING NULL,
            [Suffix] STRING NULL,
            [ProfessionalSuffix] STRING NULL,
            [PreferredName] STRING NULL,
            [NickName] STRING NULL,
            [DateOfBirth] DATETIME NULL,
            [SpecifiedAge] INT NOT NULL DEFAULT 21,
            [GenderId] INT NOT NULL,
            [Deleted] BIT NOT NULL DEFAULT 0,
            CONSTRAINT [PK_Persons] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_Persons_Genders] FOREIGN KEY ([GenderId]) REFERENCES [Genders] ([Id])
     );

        CREATE INDEX [IX_FirstName_MiddleName_LastName] ON [Persons] ([LastName], [FirstName], [MiddleName]);

        CREATE TABLE [Users] (
            [Id] INT IDENTITY NOT NULL,
            [PersonId] INT NOT NULL,
            [LoginName] STRING NOT NULL,
            [PasswordHash] STRING NULL,
            [LockedOut] BIT NOT NULL,
            [Expiry] DATETIME NULL,
            [Deleted] BIT NOT NULL DEFAULT 0,
            CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
        );

        CREATE INDEX [IX_Users_LoginName] ON [Users] ([Deleted], [LoginName], [Id]);

            CREATE TABLE [Roles] (
            [Id] INT IDENTITY NOT NULL,
            [RoleName] STRING NOT NULL,
            [IsAdmin] BIT NOT NULL DEFAULT 0,
            [RoleFlags] INT NOT NULL DEFAULT 0,
            [Deleted] BIT NOT NULL DEFAULT 0,
            CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
        );

            -- Requires these tables to exist first: Roles, Users
        CREATE TABLE [UserRoles] (
            [Id] INT IDENTITY NOT NULL,
            [RoleId] INT NOT NULL,
            [UserId] INT NOT NULL,
            [Deleted] BIT NOT NULL DEFAULT 0,
            CONSTRAINT [PK_UserRoles] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]),
            CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
        );

        CREATE TABLE [Events] (
            [Id] INT IDENTITY NOT NULL,
            [EventName] STRING NOT NULL,
            [EventDescription] STRING NULL,
            [StartDate] DATETIME NULL,
            [EndDate] DATETIME NULL,
            [StartTime] TIME NULL,
            [EndTime] TIME NULL,
            [IsActive] BIT NOT NULL DEFAULT 1,
            [IsTentative] BIT NOT NULL DEFAULT 0,
            [IsInPlanning] BIT NOT NULL DEFAULT 0,
            [HasEnding] BIT NOT NULL DEFAULT 0,
            [HasBeginning] BIT NOT NULL DEFAULT 0,
            [PublicVisible] BIT NOT NULL DEFAULT 1,
            [Location] STRING NULL,
            [Name] STRING NULL,
            [Description] STRING NULL,
            [EventDateStart] DATETIME NULL,
            [EventDateEnd] DATETIME NULL,
            [Deleted] BIT NOT NULL DEFAULT 0,
            CONSTRAINT [PK_Events] PRIMARY KEY ([Id])
        );

    
    """;
}
