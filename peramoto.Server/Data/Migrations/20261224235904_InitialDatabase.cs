using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace peramoto.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Agencies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AgencyType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ParentAgencyId = table.Column<long>(type: "bigint", nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Agencies", x => x.Id);
                    table.CheckConstraint("CK_Agencies_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                    table.CheckConstraint("CK_Agencies_Parent", "[ParentAgencyId] IS NULL OR [ParentAgencyId] <> [Id]");
                    table.ForeignKey(
                        name: "FK_Agencies_Agencies_ParentAgencyId",
                        column: x => x.ParentAgencyId,
                        principalTable: "Agencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BudgetVersions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FiscalYear = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reading = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetVersions", x => x.Id);
                    table.CheckConstraint("CK_BudgetVersions_FiscalYear", "[FiscalYear] BETWEEN 1900 AND 9999");
                    table.CheckConstraint("CK_BudgetVersions_Stage", "[Stage] IN ('NEP', 'House', 'Senate', 'Bicam', 'GAA')");
                });

            migrationBuilder.CreateTable(
                name: "DataSources",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BaseUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Attribution = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataSources", x => x.Id);
                    table.CheckConstraint("CK_DataSources_SourceType", "[SourceType] IN ('Official', 'Independent', 'Citizen')");
                });

            migrationBuilder.CreateTable(
                name: "GeographicAreas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AreaType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ParentAreaId = table.Column<long>(type: "bigint", nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeographicAreas", x => x.Id);
                    table.CheckConstraint("CK_GeographicAreas_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                    table.CheckConstraint("CK_GeographicAreas_Parent", "[ParentAreaId] IS NULL OR [ParentAreaId] <> [Id]");
                    table.CheckConstraint("CK_GeographicAreas_Type", "[AreaType] IN ('Region', 'Province', 'Municipality', 'City')");
                    table.ForeignKey(
                        name: "FK_GeographicAreas_GeographicAreas_ParentAreaId",
                        column: x => x.ParentAreaId,
                        principalTable: "GeographicAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LegislativeDistricts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegislativeDistricts", x => x.Id);
                    table.CheckConstraint("CK_LegislativeDistricts_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                });

            migrationBuilder.CreateTable(
                name: "ProjectCategories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ParentCategoryId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectCategories", x => x.Id);
                    table.CheckConstraint("CK_ProjectCategories_Parent", "[ParentCategoryId] IS NULL OR [ParentCategoryId] <> [Id]");
                    table.ForeignKey(
                        name: "FK_ProjectCategories_ProjectCategories_ParentCategoryId",
                        column: x => x.ParentCategoryId,
                        principalTable: "ProjectCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SourceDatasets",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataSourceId = table.Column<long>(type: "bigint", nullable: false),
                    DatasetKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FiscalYear = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CoverageNote = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceDatasets", x => x.Id);
                    table.CheckConstraint("CK_SourceDatasets_FiscalYear", "[FiscalYear] IS NULL OR [FiscalYear] BETWEEN 1900 AND 9999");
                    table.ForeignKey(
                        name: "FK_SourceDatasets_DataSources_DataSourceId",
                        column: x => x.DataSourceId,
                        principalTable: "DataSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SourceDocuments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataSourceId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Publisher = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OfficialUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    AccessUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    ContentSha256 = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SourceDocuments_DataSources_DataSourceId",
                        column: x => x.DataSourceId,
                        principalTable: "DataSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Projects",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CanonicalName = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjectCategoryId = table.Column<long>(type: "bigint", nullable: true),
                    IdentityStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Projects_ProjectCategories_ProjectCategoryId",
                        column: x => x.ProjectCategoryId,
                        principalTable: "ProjectCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceDatasetId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SourceRevision = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Fingerprint = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    NormalizerVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FailureSummary = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.UniqueConstraint("AK_ImportBatches_Id_SourceDatasetId", x => new { x.Id, x.SourceDatasetId });
                    table.CheckConstraint("CK_ImportBatches_Status", "[Status] IN ('Staging', 'Validated', 'Published', 'Unchanged', 'Failed')");
                    table.CheckConstraint("CK_ImportBatches_Times", "[CompletedAtUtc] IS NULL OR [CompletedAtUtc] >= [StartedAtUtc]");
                    table.ForeignKey(
                        name: "FK_ImportBatches_SourceDatasets_SourceDatasetId",
                        column: x => x.SourceDatasetId,
                        principalTable: "SourceDatasets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExternalIdentifiers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataSourceId = table.Column<long>(type: "bigint", nullable: false),
                    Namespace = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ExternalValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    AgencyId = table.Column<long>(type: "bigint", nullable: true),
                    GeographicAreaId = table.Column<long>(type: "bigint", nullable: true),
                    LegislativeDistrictId = table.Column<long>(type: "bigint", nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalIdentifiers", x => x.Id);
                    table.CheckConstraint("CK_ExternalIdentifiers_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                    table.CheckConstraint("CK_ExternalIdentifiers_Target", "(CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [AgencyId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [GeographicAreaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [LegislativeDistrictId] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_ExternalIdentifiers_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExternalIdentifiers_DataSources_DataSourceId",
                        column: x => x.DataSourceId,
                        principalTable: "DataSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExternalIdentifiers_GeographicAreas_GeographicAreaId",
                        column: x => x.GeographicAreaId,
                        principalTable: "GeographicAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExternalIdentifiers_LegislativeDistricts_LegislativeDistrictId",
                        column: x => x.LegislativeDistrictId,
                        principalTable: "LegislativeDistricts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExternalIdentifiers_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DatasetCoverage",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImportBatchId = table.Column<long>(type: "bigint", nullable: false),
                    BudgetVersionId = table.Column<long>(type: "bigint", nullable: true),
                    ScopeDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Completeness = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Limitations = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatasetCoverage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DatasetCoverage_BudgetVersions_BudgetVersionId",
                        column: x => x.BudgetVersionId,
                        principalTable: "BudgetVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatasetCoverage_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DatasetPublications",
                columns: table => new
                {
                    SourceDatasetId = table.Column<long>(type: "bigint", nullable: false),
                    ActiveImportBatchId = table.Column<long>(type: "bigint", nullable: true),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatasetPublications", x => x.SourceDatasetId);
                    table.CheckConstraint("CK_DatasetPublications_Active", "([ActiveImportBatchId] IS NULL AND [PublishedAtUtc] IS NULL) OR ([ActiveImportBatchId] IS NOT NULL AND [PublishedAtUtc] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_DatasetPublications_ImportBatches_ActiveImportBatchId_SourceDatasetId",
                        columns: x => new { x.ActiveImportBatchId, x.SourceDatasetId },
                        principalTable: "ImportBatches",
                        principalColumns: new[] { "Id", "SourceDatasetId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatasetPublications_SourceDatasets_SourceDatasetId",
                        column: x => x.SourceDatasetId,
                        principalTable: "SourceDatasets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DataSyncHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceDatasetId = table.Column<long>(type: "bigint", nullable: false),
                    ImportBatchId = table.Column<long>(type: "bigint", nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastSequence = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataSyncHistory", x => x.Id);
                    table.CheckConstraint("CK_DataSyncHistory_Times", "[FinishedAtUtc] IS NULL OR [FinishedAtUtc] >= [StartedAtUtc]");
                    table.ForeignKey(
                        name: "FK_DataSyncHistory_ImportBatches_ImportBatchId_SourceDatasetId",
                        columns: x => new { x.ImportBatchId, x.SourceDatasetId },
                        principalTable: "ImportBatches",
                        principalColumns: new[] { "Id", "SourceDatasetId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DataSyncHistory_SourceDatasets_SourceDatasetId",
                        column: x => x.SourceDatasetId,
                        principalTable: "SourceDatasets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RawResponses",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImportBatchId = table.Column<long>(type: "bigint", nullable: false),
                    RequestUri = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    RequestKey = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    FetchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HttpStatus = table.Column<short>(type: "smallint", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ETag = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContentSha256 = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    Body = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    PriorRawResponseId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RawResponses", x => x.Id);
                    table.CheckConstraint("CK_RawResponses_Content", "([HttpStatus] = 304 AND [PriorRawResponseId] IS NOT NULL AND [Body] IS NULL) OR ([HttpStatus] >= 200 AND [HttpStatus] < 300 AND [Body] IS NOT NULL AND [ContentSha256] IS NOT NULL AND [PriorRawResponseId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_RawResponses_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RawResponses_RawResponses_PriorRawResponseId",
                        column: x => x.PriorRawResponseId,
                        principalTable: "RawResponses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SourceObservations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RawResponseId = table.Column<long>(type: "bigint", nullable: false),
                    RecordLocator = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordKind = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ObservedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceObservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SourceObservations_RawResponses_RawResponseId",
                        column: x => x.RawResponseId,
                        principalTable: "RawResponses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BudgetFacts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImportBatchId = table.Column<long>(type: "bigint", nullable: false),
                    BudgetVersionId = table.Column<long>(type: "bigint", nullable: false),
                    ParentBudgetFactId = table.Column<long>(type: "bigint", nullable: true),
                    FactKind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: true),
                    AmountState = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", nullable: false),
                    AppropriationScope = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetFacts", x => x.Id);
                    table.UniqueConstraint("AK_BudgetFacts_Id_ImportBatchId_BudgetVersionId", x => new { x.Id, x.ImportBatchId, x.BudgetVersionId });
                    table.CheckConstraint("CK_BudgetFacts_AmountState", "([AmountState] = 'Known' AND [Amount] IS NOT NULL) OR ([AmountState] IN ('Absent', 'Unknown') AND [Amount] IS NULL)");
                    table.CheckConstraint("CK_BudgetFacts_Currency", "[CurrencyCode] = 'PHP'");
                    table.CheckConstraint("CK_BudgetFacts_Parent", "[ParentBudgetFactId] IS NULL OR [ParentBudgetFactId] <> [Id]");
                    table.ForeignKey(
                        name: "FK_BudgetFacts_BudgetFacts_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                        columns: x => new { x.ParentBudgetFactId, x.ImportBatchId, x.BudgetVersionId },
                        principalTable: "BudgetFacts",
                        principalColumns: new[] { "Id", "ImportBatchId", "BudgetVersionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BudgetFacts_BudgetVersions_BudgetVersionId",
                        column: x => x.BudgetVersionId,
                        principalTable: "BudgetVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BudgetFacts_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BudgetFacts_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DistrictAreas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LegislativeDistrictId = table.Column<long>(type: "bigint", nullable: false),
                    GeographicAreaId = table.Column<long>(type: "bigint", nullable: false),
                    RelationshipType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DistrictAreas", x => x.Id);
                    table.CheckConstraint("CK_DistrictAreas_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                    table.ForeignKey(
                        name: "FK_DistrictAreas_GeographicAreas_GeographicAreaId",
                        column: x => x.GeographicAreaId,
                        principalTable: "GeographicAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DistrictAreas_LegislativeDistricts_LegislativeDistrictId",
                        column: x => x.LegislativeDistrictId,
                        principalTable: "LegislativeDistricts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DistrictAreas_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectAgencies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    AgencyId = table.Column<long>(type: "bigint", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectAgencies", x => x.Id);
                    table.CheckConstraint("CK_ProjectAgencies_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                    table.ForeignKey(
                        name: "FK_ProjectAgencies_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectAgencies_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectAgencies_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectDocuments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    SourceDocumentId = table.Column<long>(type: "bigint", nullable: false),
                    RelationshipType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PageReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_SourceDocuments_SourceDocumentId",
                        column: x => x.SourceDocumentId,
                        principalTable: "SourceDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectDocuments_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectLocations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    GeographicAreaId = table.Column<long>(type: "bigint", nullable: true),
                    LegislativeDistrictId = table.Column<long>(type: "bigint", nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    LocationType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectLocations", x => x.Id);
                    table.CheckConstraint("CK_ProjectLocations_Coordinates", "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND [Latitude] BETWEEN -90 AND 90 AND [Longitude] BETWEEN -180 AND 180)");
                    table.CheckConstraint("CK_ProjectLocations_Location", "[GeographicAreaId] IS NOT NULL OR [LegislativeDistrictId] IS NOT NULL OR [Latitude] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ProjectLocations_GeographicAreas_GeographicAreaId",
                        column: x => x.GeographicAreaId,
                        principalTable: "GeographicAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectLocations_LegislativeDistricts_LegislativeDistrictId",
                        column: x => x.LegislativeDistrictId,
                        principalTable: "LegislativeDistricts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectLocations_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectLocations_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FactAgencies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BudgetFactId = table.Column<long>(type: "bigint", nullable: false),
                    AgencyId = table.Column<long>(type: "bigint", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AttributedAmount = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: true),
                    AttributionMethod = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactAgencies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FactAgencies_Agencies_AgencyId",
                        column: x => x.AgencyId,
                        principalTable: "Agencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactAgencies_BudgetFacts_BudgetFactId",
                        column: x => x.BudgetFactId,
                        principalTable: "BudgetFacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactAgencies_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FactEvidence",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BudgetFactId = table.Column<long>(type: "bigint", nullable: false),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: false),
                    SourceDocumentId = table.Column<long>(type: "bigint", nullable: true),
                    PageReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FieldLocator = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EvidenceRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactEvidence", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FactEvidence_BudgetFacts_BudgetFactId",
                        column: x => x.BudgetFactId,
                        principalTable: "BudgetFacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactEvidence_SourceDocuments_SourceDocumentId",
                        column: x => x.SourceDocumentId,
                        principalTable: "SourceDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactEvidence_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FactProjectLinks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BudgetFactId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    RelationshipType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DecisionStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MatchMethod = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Confidence = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SourceObservationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactProjectLinks", x => x.Id);
                    table.CheckConstraint("CK_FactProjectLinks_Confidence", "[Confidence] IS NULL OR [Confidence] BETWEEN 0 AND 1");
                    table.ForeignKey(
                        name: "FK_FactProjectLinks_BudgetFacts_BudgetFactId",
                        column: x => x.BudgetFactId,
                        principalTable: "BudgetFacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactProjectLinks_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactProjectLinks_SourceObservations_SourceObservationId",
                        column: x => x.SourceObservationId,
                        principalTable: "SourceObservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FactMatchReviews",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FactProjectLinkId = table.Column<long>(type: "bigint", nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewerReference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactMatchReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FactMatchReviews_FactProjectLinks_FactProjectLinkId",
                        column: x => x.FactProjectLinkId,
                        principalTable: "FactProjectLinks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Agencies_ParentAgencyId",
                table: "Agencies",
                column: "ParentAgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetFacts_BudgetVersionId",
                table: "BudgetFacts",
                column: "BudgetVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetFacts_ImportBatchId_BudgetVersionId_FactKind",
                table: "BudgetFacts",
                columns: new[] { "ImportBatchId", "BudgetVersionId", "FactKind" })
                .Annotation("SqlServer:Include", new[] { "Amount", "ParentBudgetFactId" });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetFacts_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                table: "BudgetFacts",
                columns: new[] { "ParentBudgetFactId", "ImportBatchId", "BudgetVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetFacts_SourceObservationId",
                table: "BudgetFacts",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetVersions_FiscalYear_Stage_Reading",
                table: "BudgetVersions",
                columns: new[] { "FiscalYear", "Stage", "Reading" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DatasetCoverage_BudgetVersionId",
                table: "DatasetCoverage",
                column: "BudgetVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_DatasetCoverage_ImportBatchId",
                table: "DatasetCoverage",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_DatasetPublications_ActiveImportBatchId_SourceDatasetId",
                table: "DatasetPublications",
                columns: new[] { "ActiveImportBatchId", "SourceDatasetId" });

            migrationBuilder.CreateIndex(
                name: "IX_DataSyncHistory_ImportBatchId_SourceDatasetId",
                table: "DataSyncHistory",
                columns: new[] { "ImportBatchId", "SourceDatasetId" });

            migrationBuilder.CreateIndex(
                name: "IX_DataSyncHistory_SourceDatasetId_StartedAtUtc",
                table: "DataSyncHistory",
                columns: new[] { "SourceDatasetId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DistrictAreas_GeographicAreaId",
                table: "DistrictAreas",
                column: "GeographicAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_DistrictAreas_LegislativeDistrictId",
                table: "DistrictAreas",
                column: "LegislativeDistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_DistrictAreas_SourceObservationId",
                table: "DistrictAreas",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalIdentifiers_AgencyId",
                table: "ExternalIdentifiers",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalIdentifiers_DataSourceId_Namespace_ExternalValue",
                table: "ExternalIdentifiers",
                columns: new[] { "DataSourceId", "Namespace", "ExternalValue" });

            migrationBuilder.CreateIndex(
                name: "IX_ExternalIdentifiers_GeographicAreaId",
                table: "ExternalIdentifiers",
                column: "GeographicAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalIdentifiers_LegislativeDistrictId",
                table: "ExternalIdentifiers",
                column: "LegislativeDistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalIdentifiers_ProjectId",
                table: "ExternalIdentifiers",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_FactAgencies_AgencyId_BudgetFactId",
                table: "FactAgencies",
                columns: new[] { "AgencyId", "BudgetFactId" });

            migrationBuilder.CreateIndex(
                name: "IX_FactAgencies_BudgetFactId",
                table: "FactAgencies",
                column: "BudgetFactId");

            migrationBuilder.CreateIndex(
                name: "IX_FactAgencies_SourceObservationId",
                table: "FactAgencies",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_FactEvidence_BudgetFactId",
                table: "FactEvidence",
                column: "BudgetFactId");

            migrationBuilder.CreateIndex(
                name: "IX_FactEvidence_SourceDocumentId",
                table: "FactEvidence",
                column: "SourceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_FactEvidence_SourceObservationId",
                table: "FactEvidence",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_FactMatchReviews_FactProjectLinkId",
                table: "FactMatchReviews",
                column: "FactProjectLinkId");

            migrationBuilder.CreateIndex(
                name: "IX_FactProjectLinks_BudgetFactId_DecisionStatus_ProjectId",
                table: "FactProjectLinks",
                columns: new[] { "BudgetFactId", "DecisionStatus", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FactProjectLinks_ProjectId_DecisionStatus_BudgetFactId",
                table: "FactProjectLinks",
                columns: new[] { "ProjectId", "DecisionStatus", "BudgetFactId" });

            migrationBuilder.CreateIndex(
                name: "IX_FactProjectLinks_SourceObservationId",
                table: "FactProjectLinks",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_GeographicAreas_ParentAreaId_AreaType_Name",
                table: "GeographicAreas",
                columns: new[] { "ParentAreaId", "AreaType", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_SourceDatasetId_Status_StartedAtUtc",
                table: "ImportBatches",
                columns: new[] { "SourceDatasetId", "Status", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAgencies_AgencyId",
                table: "ProjectAgencies",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAgencies_ProjectId_AgencyId",
                table: "ProjectAgencies",
                columns: new[] { "ProjectId", "AgencyId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAgencies_SourceObservationId",
                table: "ProjectAgencies",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCategories_ParentCategoryId",
                table: "ProjectCategories",
                column: "ParentCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_ProjectId_SourceDocumentId",
                table: "ProjectDocuments",
                columns: new[] { "ProjectId", "SourceDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_SourceDocumentId",
                table: "ProjectDocuments",
                column: "SourceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocuments_SourceObservationId",
                table: "ProjectDocuments",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLocations_GeographicAreaId",
                table: "ProjectLocations",
                column: "GeographicAreaId",
                filter: "[GeographicAreaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLocations_LegislativeDistrictId",
                table: "ProjectLocations",
                column: "LegislativeDistrictId",
                filter: "[LegislativeDistrictId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLocations_ProjectId",
                table: "ProjectLocations",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLocations_SourceObservationId",
                table: "ProjectLocations",
                column: "SourceObservationId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLocations_VerificationStatus_Latitude_Longitude",
                table: "ProjectLocations",
                columns: new[] { "VerificationStatus", "Latitude", "Longitude" },
                filter: "[Latitude] IS NOT NULL AND [Longitude] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_ProjectCategoryId",
                table: "Projects",
                column: "ProjectCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_RawResponses_ImportBatchId_RequestKey",
                table: "RawResponses",
                columns: new[] { "ImportBatchId", "RequestKey" });

            migrationBuilder.CreateIndex(
                name: "IX_RawResponses_PriorRawResponseId",
                table: "RawResponses",
                column: "PriorRawResponseId");

            migrationBuilder.CreateIndex(
                name: "IX_SourceDatasets_DataSourceId_DatasetKey_FiscalYear",
                table: "SourceDatasets",
                columns: new[] { "DataSourceId", "DatasetKey", "FiscalYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SourceDocuments_DataSourceId",
                table: "SourceDocuments",
                column: "DataSourceId");

            migrationBuilder.CreateIndex(
                name: "IX_SourceObservations_RawResponseId",
                table: "SourceObservations",
                column: "RawResponseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DatasetCoverage");

            migrationBuilder.DropTable(
                name: "DatasetPublications");

            migrationBuilder.DropTable(
                name: "DataSyncHistory");

            migrationBuilder.DropTable(
                name: "DistrictAreas");

            migrationBuilder.DropTable(
                name: "ExternalIdentifiers");

            migrationBuilder.DropTable(
                name: "FactAgencies");

            migrationBuilder.DropTable(
                name: "FactEvidence");

            migrationBuilder.DropTable(
                name: "FactMatchReviews");

            migrationBuilder.DropTable(
                name: "ProjectAgencies");

            migrationBuilder.DropTable(
                name: "ProjectDocuments");

            migrationBuilder.DropTable(
                name: "ProjectLocations");

            migrationBuilder.DropTable(
                name: "FactProjectLinks");

            migrationBuilder.DropTable(
                name: "Agencies");

            migrationBuilder.DropTable(
                name: "SourceDocuments");

            migrationBuilder.DropTable(
                name: "GeographicAreas");

            migrationBuilder.DropTable(
                name: "LegislativeDistricts");

            migrationBuilder.DropTable(
                name: "BudgetFacts");

            migrationBuilder.DropTable(
                name: "Projects");

            migrationBuilder.DropTable(
                name: "BudgetVersions");

            migrationBuilder.DropTable(
                name: "SourceObservations");

            migrationBuilder.DropTable(
                name: "ProjectCategories");

            migrationBuilder.DropTable(
                name: "RawResponses");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropTable(
                name: "SourceDatasets");

            migrationBuilder.DropTable(
                name: "DataSources");
        }
    }
}
