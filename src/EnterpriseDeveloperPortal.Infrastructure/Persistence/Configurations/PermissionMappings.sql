-- SQL script to create Permissions and Roles tables in cfg schema
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'cfg')
    EXEC('CREATE SCHEMA cfg');

IF OBJECT_ID('cfg.Roles', 'U') IS NULL
BEGIN
    CREATE TABLE cfg.Roles (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        Name nvarchar(200) NOT NULL,
        Description nvarchar(1000) NULL,
        CreationTime datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
        LastModificationTime datetime2 NULL,
        CreatedBy nvarchar(256) NULL,
        LastModifiedBy nvarchar(256) NULL,
        IsDeleted bit NOT NULL DEFAULT(0),
        RowVersion rowversion NOT NULL
    );

    CREATE INDEX IX_Roles_Name ON cfg.Roles(Name);
END

IF OBJECT_ID('cfg.Permissions', 'U') IS NULL
BEGIN
    CREATE TABLE cfg.Permissions (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        ProjectId uniqueidentifier NULL,
        ResourceType nvarchar(100) NOT NULL,
        ResourceIdentifier nvarchar(500) NOT NULL,
        Action nvarchar(100) NOT NULL,
        Description nvarchar(1000) NULL,
        CreationTime datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
        LastModificationTime datetime2 NULL,
        CreatedBy nvarchar(256) NULL,
        LastModifiedBy nvarchar(256) NULL,
        IsDeleted bit NOT NULL DEFAULT(0),
        RowVersion rowversion NOT NULL
    );

    CREATE INDEX IX_Permissions_ProjectId ON cfg.Permissions(ProjectId);
    CREATE INDEX IX_Permissions_Composite ON cfg.Permissions(ResourceType, ResourceIdentifier, Action);
END

PRINT 'Roles and Permissions tables created.';
