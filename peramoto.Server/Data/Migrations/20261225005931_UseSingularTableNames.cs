using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace peramoto.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class UseSingularTableNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Agencies_Agencies_ParentAgencyId",
                table: "Agencies");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFacts_BudgetFacts_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                table: "BudgetFacts");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFacts_BudgetVersions_BudgetVersionId",
                table: "BudgetFacts");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFacts_ImportBatches_ImportBatchId",
                table: "BudgetFacts");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFacts_SourceObservations_SourceObservationId",
                table: "BudgetFacts");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetCoverage_BudgetVersions_BudgetVersionId",
                table: "DatasetCoverage");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetCoverage_ImportBatches_ImportBatchId",
                table: "DatasetCoverage");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetPublications_ImportBatches_ActiveImportBatchId_SourceDatasetId",
                table: "DatasetPublications");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetPublications_SourceDatasets_SourceDatasetId",
                table: "DatasetPublications");

            migrationBuilder.DropForeignKey(
                name: "FK_DataSyncHistory_ImportBatches_ImportBatchId_SourceDatasetId",
                table: "DataSyncHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_DataSyncHistory_SourceDatasets_SourceDatasetId",
                table: "DataSyncHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_DistrictAreas_GeographicAreas_GeographicAreaId",
                table: "DistrictAreas");

            migrationBuilder.DropForeignKey(
                name: "FK_DistrictAreas_LegislativeDistricts_LegislativeDistrictId",
                table: "DistrictAreas");

            migrationBuilder.DropForeignKey(
                name: "FK_DistrictAreas_SourceObservations_SourceObservationId",
                table: "DistrictAreas");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifiers_Agencies_AgencyId",
                table: "ExternalIdentifiers");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifiers_DataSources_DataSourceId",
                table: "ExternalIdentifiers");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifiers_GeographicAreas_GeographicAreaId",
                table: "ExternalIdentifiers");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifiers_LegislativeDistricts_LegislativeDistrictId",
                table: "ExternalIdentifiers");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifiers_Projects_ProjectId",
                table: "ExternalIdentifiers");

            migrationBuilder.DropForeignKey(
                name: "FK_FactAgencies_Agencies_AgencyId",
                table: "FactAgencies");

            migrationBuilder.DropForeignKey(
                name: "FK_FactAgencies_BudgetFacts_BudgetFactId",
                table: "FactAgencies");

            migrationBuilder.DropForeignKey(
                name: "FK_FactAgencies_SourceObservations_SourceObservationId",
                table: "FactAgencies");

            migrationBuilder.DropForeignKey(
                name: "FK_FactEvidence_BudgetFacts_BudgetFactId",
                table: "FactEvidence");

            migrationBuilder.DropForeignKey(
                name: "FK_FactEvidence_SourceDocuments_SourceDocumentId",
                table: "FactEvidence");

            migrationBuilder.DropForeignKey(
                name: "FK_FactEvidence_SourceObservations_SourceObservationId",
                table: "FactEvidence");

            migrationBuilder.DropForeignKey(
                name: "FK_FactMatchReviews_FactProjectLinks_FactProjectLinkId",
                table: "FactMatchReviews");

            migrationBuilder.DropForeignKey(
                name: "FK_FactProjectLinks_BudgetFacts_BudgetFactId",
                table: "FactProjectLinks");

            migrationBuilder.DropForeignKey(
                name: "FK_FactProjectLinks_Projects_ProjectId",
                table: "FactProjectLinks");

            migrationBuilder.DropForeignKey(
                name: "FK_FactProjectLinks_SourceObservations_SourceObservationId",
                table: "FactProjectLinks");

            migrationBuilder.DropForeignKey(
                name: "FK_GeographicAreas_GeographicAreas_ParentAreaId",
                table: "GeographicAreas");

            migrationBuilder.DropForeignKey(
                name: "FK_ImportBatches_SourceDatasets_SourceDatasetId",
                table: "ImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAgencies_Agencies_AgencyId",
                table: "ProjectAgencies");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAgencies_Projects_ProjectId",
                table: "ProjectAgencies");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAgencies_SourceObservations_SourceObservationId",
                table: "ProjectAgencies");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCategories_ProjectCategories_ParentCategoryId",
                table: "ProjectCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDocuments_Projects_ProjectId",
                table: "ProjectDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDocuments_SourceDocuments_SourceDocumentId",
                table: "ProjectDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDocuments_SourceObservations_SourceObservationId",
                table: "ProjectDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocations_GeographicAreas_GeographicAreaId",
                table: "ProjectLocations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocations_LegislativeDistricts_LegislativeDistrictId",
                table: "ProjectLocations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocations_Projects_ProjectId",
                table: "ProjectLocations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocations_SourceObservations_SourceObservationId",
                table: "ProjectLocations");

            migrationBuilder.DropForeignKey(
                name: "FK_Projects_ProjectCategories_ProjectCategoryId",
                table: "Projects");

            migrationBuilder.DropForeignKey(
                name: "FK_RawResponses_ImportBatches_ImportBatchId",
                table: "RawResponses");

            migrationBuilder.DropForeignKey(
                name: "FK_RawResponses_RawResponses_PriorRawResponseId",
                table: "RawResponses");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceDatasets_DataSources_DataSourceId",
                table: "SourceDatasets");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceDocuments_DataSources_DataSourceId",
                table: "SourceDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceObservations_RawResponses_RawResponseId",
                table: "SourceObservations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SourceObservations",
                table: "SourceObservations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SourceDocuments",
                table: "SourceDocuments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SourceDatasets",
                table: "SourceDatasets");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RawResponses",
                table: "RawResponses");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Projects",
                table: "Projects");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectLocations",
                table: "ProjectLocations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectDocuments",
                table: "ProjectDocuments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectCategories",
                table: "ProjectCategories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectAgencies",
                table: "ProjectAgencies");

            migrationBuilder.DropPrimaryKey(
                name: "PK_LegislativeDistricts",
                table: "LegislativeDistricts");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ImportBatches_Id_SourceDatasetId",
                table: "ImportBatches");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ImportBatches",
                table: "ImportBatches");

            migrationBuilder.DropPrimaryKey(
                name: "PK_GeographicAreas",
                table: "GeographicAreas");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FactProjectLinks",
                table: "FactProjectLinks");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FactMatchReviews",
                table: "FactMatchReviews");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FactAgencies",
                table: "FactAgencies");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ExternalIdentifiers",
                table: "ExternalIdentifiers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DistrictAreas",
                table: "DistrictAreas");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DataSources",
                table: "DataSources");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DatasetPublications",
                table: "DatasetPublications");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetVersions",
                table: "BudgetVersions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_BudgetFacts_Id_ImportBatchId_BudgetVersionId",
                table: "BudgetFacts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetFacts",
                table: "BudgetFacts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Agencies",
                table: "Agencies");

            migrationBuilder.RenameTable(
                name: "SourceObservations",
                newName: "SourceObservation");

            migrationBuilder.RenameTable(
                name: "SourceDocuments",
                newName: "SourceDocument");

            migrationBuilder.RenameTable(
                name: "SourceDatasets",
                newName: "SourceDataset");

            migrationBuilder.RenameTable(
                name: "RawResponses",
                newName: "RawResponse");

            migrationBuilder.RenameTable(
                name: "Projects",
                newName: "Project");

            migrationBuilder.RenameTable(
                name: "ProjectLocations",
                newName: "ProjectLocation");

            migrationBuilder.RenameTable(
                name: "ProjectDocuments",
                newName: "ProjectDocument");

            migrationBuilder.RenameTable(
                name: "ProjectCategories",
                newName: "ProjectCategory");

            migrationBuilder.RenameTable(
                name: "ProjectAgencies",
                newName: "ProjectAgency");

            migrationBuilder.RenameTable(
                name: "LegislativeDistricts",
                newName: "LegislativeDistrict");

            migrationBuilder.RenameTable(
                name: "ImportBatches",
                newName: "ImportBatch");

            migrationBuilder.RenameTable(
                name: "GeographicAreas",
                newName: "GeographicArea");

            migrationBuilder.RenameTable(
                name: "FactProjectLinks",
                newName: "FactProjectLink");

            migrationBuilder.RenameTable(
                name: "FactMatchReviews",
                newName: "FactMatchReview");

            migrationBuilder.RenameTable(
                name: "FactAgencies",
                newName: "FactAgency");

            migrationBuilder.RenameTable(
                name: "ExternalIdentifiers",
                newName: "ExternalIdentifier");

            migrationBuilder.RenameTable(
                name: "DistrictAreas",
                newName: "DistrictArea");

            migrationBuilder.RenameTable(
                name: "DataSources",
                newName: "DataSource");

            migrationBuilder.RenameTable(
                name: "DatasetPublications",
                newName: "DatasetPublication");

            migrationBuilder.RenameTable(
                name: "BudgetVersions",
                newName: "BudgetVersion");

            migrationBuilder.RenameTable(
                name: "BudgetFacts",
                newName: "BudgetFact");

            migrationBuilder.RenameTable(
                name: "Agencies",
                newName: "Agency");

            migrationBuilder.RenameIndex(
                name: "IX_SourceObservations_RawResponseId",
                table: "SourceObservation",
                newName: "IX_SourceObservation_RawResponseId");

            migrationBuilder.RenameIndex(
                name: "IX_SourceDocuments_DataSourceId",
                table: "SourceDocument",
                newName: "IX_SourceDocument_DataSourceId");

            migrationBuilder.RenameIndex(
                name: "IX_SourceDatasets_DataSourceId_DatasetKey_FiscalYear",
                table: "SourceDataset",
                newName: "IX_SourceDataset_DataSourceId_DatasetKey_FiscalYear");

            migrationBuilder.RenameIndex(
                name: "IX_RawResponses_PriorRawResponseId",
                table: "RawResponse",
                newName: "IX_RawResponse_PriorRawResponseId");

            migrationBuilder.RenameIndex(
                name: "IX_RawResponses_ImportBatchId_RequestKey",
                table: "RawResponse",
                newName: "IX_RawResponse_ImportBatchId_RequestKey");

            migrationBuilder.RenameIndex(
                name: "IX_Projects_ProjectCategoryId",
                table: "Project",
                newName: "IX_Project_ProjectCategoryId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocations_VerificationStatus_Latitude_Longitude",
                table: "ProjectLocation",
                newName: "IX_ProjectLocation_VerificationStatus_Latitude_Longitude");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocations_SourceObservationId",
                table: "ProjectLocation",
                newName: "IX_ProjectLocation_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocations_ProjectId",
                table: "ProjectLocation",
                newName: "IX_ProjectLocation_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocations_LegislativeDistrictId",
                table: "ProjectLocation",
                newName: "IX_ProjectLocation_LegislativeDistrictId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocations_GeographicAreaId",
                table: "ProjectLocation",
                newName: "IX_ProjectLocation_GeographicAreaId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectDocuments_SourceObservationId",
                table: "ProjectDocument",
                newName: "IX_ProjectDocument_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectDocuments_SourceDocumentId",
                table: "ProjectDocument",
                newName: "IX_ProjectDocument_SourceDocumentId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectDocuments_ProjectId_SourceDocumentId",
                table: "ProjectDocument",
                newName: "IX_ProjectDocument_ProjectId_SourceDocumentId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectCategories_ParentCategoryId",
                table: "ProjectCategory",
                newName: "IX_ProjectCategory_ParentCategoryId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectAgencies_SourceObservationId",
                table: "ProjectAgency",
                newName: "IX_ProjectAgency_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectAgencies_ProjectId_AgencyId",
                table: "ProjectAgency",
                newName: "IX_ProjectAgency_ProjectId_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectAgencies_AgencyId",
                table: "ProjectAgency",
                newName: "IX_ProjectAgency_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_ImportBatches_SourceDatasetId_Status_StartedAtUtc",
                table: "ImportBatch",
                newName: "IX_ImportBatch_SourceDatasetId_Status_StartedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_GeographicAreas_ParentAreaId_AreaType_Name",
                table: "GeographicArea",
                newName: "IX_GeographicArea_ParentAreaId_AreaType_Name");

            migrationBuilder.RenameIndex(
                name: "IX_FactProjectLinks_SourceObservationId",
                table: "FactProjectLink",
                newName: "IX_FactProjectLink_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_FactProjectLinks_ProjectId_DecisionStatus_BudgetFactId",
                table: "FactProjectLink",
                newName: "IX_FactProjectLink_ProjectId_DecisionStatus_BudgetFactId");

            migrationBuilder.RenameIndex(
                name: "IX_FactProjectLinks_BudgetFactId_DecisionStatus_ProjectId",
                table: "FactProjectLink",
                newName: "IX_FactProjectLink_BudgetFactId_DecisionStatus_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_FactMatchReviews_FactProjectLinkId",
                table: "FactMatchReview",
                newName: "IX_FactMatchReview_FactProjectLinkId");

            migrationBuilder.RenameIndex(
                name: "IX_FactAgencies_SourceObservationId",
                table: "FactAgency",
                newName: "IX_FactAgency_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_FactAgencies_BudgetFactId",
                table: "FactAgency",
                newName: "IX_FactAgency_BudgetFactId");

            migrationBuilder.RenameIndex(
                name: "IX_FactAgencies_AgencyId_BudgetFactId",
                table: "FactAgency",
                newName: "IX_FactAgency_AgencyId_BudgetFactId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifiers_ProjectId",
                table: "ExternalIdentifier",
                newName: "IX_ExternalIdentifier_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifiers_LegislativeDistrictId",
                table: "ExternalIdentifier",
                newName: "IX_ExternalIdentifier_LegislativeDistrictId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifiers_GeographicAreaId",
                table: "ExternalIdentifier",
                newName: "IX_ExternalIdentifier_GeographicAreaId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifiers_DataSourceId_Namespace_ExternalValue",
                table: "ExternalIdentifier",
                newName: "IX_ExternalIdentifier_DataSourceId_Namespace_ExternalValue");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifiers_AgencyId",
                table: "ExternalIdentifier",
                newName: "IX_ExternalIdentifier_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_DistrictAreas_SourceObservationId",
                table: "DistrictArea",
                newName: "IX_DistrictArea_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_DistrictAreas_LegislativeDistrictId",
                table: "DistrictArea",
                newName: "IX_DistrictArea_LegislativeDistrictId");

            migrationBuilder.RenameIndex(
                name: "IX_DistrictAreas_GeographicAreaId",
                table: "DistrictArea",
                newName: "IX_DistrictArea_GeographicAreaId");

            migrationBuilder.RenameIndex(
                name: "IX_DatasetPublications_ActiveImportBatchId_SourceDatasetId",
                table: "DatasetPublication",
                newName: "IX_DatasetPublication_ActiveImportBatchId_SourceDatasetId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetVersions_FiscalYear_Stage_Reading",
                table: "BudgetVersion",
                newName: "IX_BudgetVersion_FiscalYear_Stage_Reading");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFacts_SourceObservationId",
                table: "BudgetFact",
                newName: "IX_BudgetFact_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFacts_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                table: "BudgetFact",
                newName: "IX_BudgetFact_ParentBudgetFactId_ImportBatchId_BudgetVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFacts_ImportBatchId_BudgetVersionId_FactKind",
                table: "BudgetFact",
                newName: "IX_BudgetFact_ImportBatchId_BudgetVersionId_FactKind");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFacts_BudgetVersionId",
                table: "BudgetFact",
                newName: "IX_BudgetFact_BudgetVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_Agencies_ParentAgencyId",
                table: "Agency",
                newName: "IX_Agency_ParentAgencyId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SourceObservation",
                table: "SourceObservation",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SourceDocument",
                table: "SourceDocument",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SourceDataset",
                table: "SourceDataset",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RawResponse",
                table: "RawResponse",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Project",
                table: "Project",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectLocation",
                table: "ProjectLocation",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectDocument",
                table: "ProjectDocument",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectCategory",
                table: "ProjectCategory",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectAgency",
                table: "ProjectAgency",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_LegislativeDistrict",
                table: "LegislativeDistrict",
                column: "Id");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ImportBatch_Id_SourceDatasetId",
                table: "ImportBatch",
                columns: new[] { "Id", "SourceDatasetId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_ImportBatch",
                table: "ImportBatch",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_GeographicArea",
                table: "GeographicArea",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FactProjectLink",
                table: "FactProjectLink",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FactMatchReview",
                table: "FactMatchReview",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FactAgency",
                table: "FactAgency",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ExternalIdentifier",
                table: "ExternalIdentifier",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DistrictArea",
                table: "DistrictArea",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DataSource",
                table: "DataSource",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DatasetPublication",
                table: "DatasetPublication",
                column: "SourceDatasetId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetVersion",
                table: "BudgetVersion",
                column: "Id");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_BudgetFact_Id_ImportBatchId_BudgetVersionId",
                table: "BudgetFact",
                columns: new[] { "Id", "ImportBatchId", "BudgetVersionId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetFact",
                table: "BudgetFact",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Agency",
                table: "Agency",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Agency_Agency_ParentAgencyId",
                table: "Agency",
                column: "ParentAgencyId",
                principalTable: "Agency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFact_BudgetFact_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                table: "BudgetFact",
                columns: new[] { "ParentBudgetFactId", "ImportBatchId", "BudgetVersionId" },
                principalTable: "BudgetFact",
                principalColumns: new[] { "Id", "ImportBatchId", "BudgetVersionId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFact_BudgetVersion_BudgetVersionId",
                table: "BudgetFact",
                column: "BudgetVersionId",
                principalTable: "BudgetVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFact_ImportBatch_ImportBatchId",
                table: "BudgetFact",
                column: "ImportBatchId",
                principalTable: "ImportBatch",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFact_SourceObservation_SourceObservationId",
                table: "BudgetFact",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetCoverage_BudgetVersion_BudgetVersionId",
                table: "DatasetCoverage",
                column: "BudgetVersionId",
                principalTable: "BudgetVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetCoverage_ImportBatch_ImportBatchId",
                table: "DatasetCoverage",
                column: "ImportBatchId",
                principalTable: "ImportBatch",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetPublication_ImportBatch_ActiveImportBatchId_SourceDatasetId",
                table: "DatasetPublication",
                columns: new[] { "ActiveImportBatchId", "SourceDatasetId" },
                principalTable: "ImportBatch",
                principalColumns: new[] { "Id", "SourceDatasetId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetPublication_SourceDataset_SourceDatasetId",
                table: "DatasetPublication",
                column: "SourceDatasetId",
                principalTable: "SourceDataset",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DataSyncHistory_ImportBatch_ImportBatchId_SourceDatasetId",
                table: "DataSyncHistory",
                columns: new[] { "ImportBatchId", "SourceDatasetId" },
                principalTable: "ImportBatch",
                principalColumns: new[] { "Id", "SourceDatasetId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DataSyncHistory_SourceDataset_SourceDatasetId",
                table: "DataSyncHistory",
                column: "SourceDatasetId",
                principalTable: "SourceDataset",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DistrictArea_GeographicArea_GeographicAreaId",
                table: "DistrictArea",
                column: "GeographicAreaId",
                principalTable: "GeographicArea",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DistrictArea_LegislativeDistrict_LegislativeDistrictId",
                table: "DistrictArea",
                column: "LegislativeDistrictId",
                principalTable: "LegislativeDistrict",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DistrictArea_SourceObservation_SourceObservationId",
                table: "DistrictArea",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifier_Agency_AgencyId",
                table: "ExternalIdentifier",
                column: "AgencyId",
                principalTable: "Agency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifier_DataSource_DataSourceId",
                table: "ExternalIdentifier",
                column: "DataSourceId",
                principalTable: "DataSource",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifier_GeographicArea_GeographicAreaId",
                table: "ExternalIdentifier",
                column: "GeographicAreaId",
                principalTable: "GeographicArea",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifier_LegislativeDistrict_LegislativeDistrictId",
                table: "ExternalIdentifier",
                column: "LegislativeDistrictId",
                principalTable: "LegislativeDistrict",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifier_Project_ProjectId",
                table: "ExternalIdentifier",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactAgency_Agency_AgencyId",
                table: "FactAgency",
                column: "AgencyId",
                principalTable: "Agency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactAgency_BudgetFact_BudgetFactId",
                table: "FactAgency",
                column: "BudgetFactId",
                principalTable: "BudgetFact",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactAgency_SourceObservation_SourceObservationId",
                table: "FactAgency",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactEvidence_BudgetFact_BudgetFactId",
                table: "FactEvidence",
                column: "BudgetFactId",
                principalTable: "BudgetFact",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactEvidence_SourceDocument_SourceDocumentId",
                table: "FactEvidence",
                column: "SourceDocumentId",
                principalTable: "SourceDocument",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactEvidence_SourceObservation_SourceObservationId",
                table: "FactEvidence",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactMatchReview_FactProjectLink_FactProjectLinkId",
                table: "FactMatchReview",
                column: "FactProjectLinkId",
                principalTable: "FactProjectLink",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactProjectLink_BudgetFact_BudgetFactId",
                table: "FactProjectLink",
                column: "BudgetFactId",
                principalTable: "BudgetFact",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactProjectLink_Project_ProjectId",
                table: "FactProjectLink",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactProjectLink_SourceObservation_SourceObservationId",
                table: "FactProjectLink",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GeographicArea_GeographicArea_ParentAreaId",
                table: "GeographicArea",
                column: "ParentAreaId",
                principalTable: "GeographicArea",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ImportBatch_SourceDataset_SourceDatasetId",
                table: "ImportBatch",
                column: "SourceDatasetId",
                principalTable: "SourceDataset",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Project_ProjectCategory_ProjectCategoryId",
                table: "Project",
                column: "ProjectCategoryId",
                principalTable: "ProjectCategory",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAgency_Agency_AgencyId",
                table: "ProjectAgency",
                column: "AgencyId",
                principalTable: "Agency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAgency_Project_ProjectId",
                table: "ProjectAgency",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAgency_SourceObservation_SourceObservationId",
                table: "ProjectAgency",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCategory_ProjectCategory_ParentCategoryId",
                table: "ProjectCategory",
                column: "ParentCategoryId",
                principalTable: "ProjectCategory",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDocument_Project_ProjectId",
                table: "ProjectDocument",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDocument_SourceDocument_SourceDocumentId",
                table: "ProjectDocument",
                column: "SourceDocumentId",
                principalTable: "SourceDocument",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDocument_SourceObservation_SourceObservationId",
                table: "ProjectDocument",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocation_GeographicArea_GeographicAreaId",
                table: "ProjectLocation",
                column: "GeographicAreaId",
                principalTable: "GeographicArea",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocation_LegislativeDistrict_LegislativeDistrictId",
                table: "ProjectLocation",
                column: "LegislativeDistrictId",
                principalTable: "LegislativeDistrict",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocation_Project_ProjectId",
                table: "ProjectLocation",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocation_SourceObservation_SourceObservationId",
                table: "ProjectLocation",
                column: "SourceObservationId",
                principalTable: "SourceObservation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RawResponse_ImportBatch_ImportBatchId",
                table: "RawResponse",
                column: "ImportBatchId",
                principalTable: "ImportBatch",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RawResponse_RawResponse_PriorRawResponseId",
                table: "RawResponse",
                column: "PriorRawResponseId",
                principalTable: "RawResponse",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceDataset_DataSource_DataSourceId",
                table: "SourceDataset",
                column: "DataSourceId",
                principalTable: "DataSource",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceDocument_DataSource_DataSourceId",
                table: "SourceDocument",
                column: "DataSourceId",
                principalTable: "DataSource",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceObservation_RawResponse_RawResponseId",
                table: "SourceObservation",
                column: "RawResponseId",
                principalTable: "RawResponse",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Agency_Agency_ParentAgencyId",
                table: "Agency");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFact_BudgetFact_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                table: "BudgetFact");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFact_BudgetVersion_BudgetVersionId",
                table: "BudgetFact");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFact_ImportBatch_ImportBatchId",
                table: "BudgetFact");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetFact_SourceObservation_SourceObservationId",
                table: "BudgetFact");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetCoverage_BudgetVersion_BudgetVersionId",
                table: "DatasetCoverage");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetCoverage_ImportBatch_ImportBatchId",
                table: "DatasetCoverage");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetPublication_ImportBatch_ActiveImportBatchId_SourceDatasetId",
                table: "DatasetPublication");

            migrationBuilder.DropForeignKey(
                name: "FK_DatasetPublication_SourceDataset_SourceDatasetId",
                table: "DatasetPublication");

            migrationBuilder.DropForeignKey(
                name: "FK_DataSyncHistory_ImportBatch_ImportBatchId_SourceDatasetId",
                table: "DataSyncHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_DataSyncHistory_SourceDataset_SourceDatasetId",
                table: "DataSyncHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_DistrictArea_GeographicArea_GeographicAreaId",
                table: "DistrictArea");

            migrationBuilder.DropForeignKey(
                name: "FK_DistrictArea_LegislativeDistrict_LegislativeDistrictId",
                table: "DistrictArea");

            migrationBuilder.DropForeignKey(
                name: "FK_DistrictArea_SourceObservation_SourceObservationId",
                table: "DistrictArea");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifier_Agency_AgencyId",
                table: "ExternalIdentifier");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifier_DataSource_DataSourceId",
                table: "ExternalIdentifier");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifier_GeographicArea_GeographicAreaId",
                table: "ExternalIdentifier");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifier_LegislativeDistrict_LegislativeDistrictId",
                table: "ExternalIdentifier");

            migrationBuilder.DropForeignKey(
                name: "FK_ExternalIdentifier_Project_ProjectId",
                table: "ExternalIdentifier");

            migrationBuilder.DropForeignKey(
                name: "FK_FactAgency_Agency_AgencyId",
                table: "FactAgency");

            migrationBuilder.DropForeignKey(
                name: "FK_FactAgency_BudgetFact_BudgetFactId",
                table: "FactAgency");

            migrationBuilder.DropForeignKey(
                name: "FK_FactAgency_SourceObservation_SourceObservationId",
                table: "FactAgency");

            migrationBuilder.DropForeignKey(
                name: "FK_FactEvidence_BudgetFact_BudgetFactId",
                table: "FactEvidence");

            migrationBuilder.DropForeignKey(
                name: "FK_FactEvidence_SourceDocument_SourceDocumentId",
                table: "FactEvidence");

            migrationBuilder.DropForeignKey(
                name: "FK_FactEvidence_SourceObservation_SourceObservationId",
                table: "FactEvidence");

            migrationBuilder.DropForeignKey(
                name: "FK_FactMatchReview_FactProjectLink_FactProjectLinkId",
                table: "FactMatchReview");

            migrationBuilder.DropForeignKey(
                name: "FK_FactProjectLink_BudgetFact_BudgetFactId",
                table: "FactProjectLink");

            migrationBuilder.DropForeignKey(
                name: "FK_FactProjectLink_Project_ProjectId",
                table: "FactProjectLink");

            migrationBuilder.DropForeignKey(
                name: "FK_FactProjectLink_SourceObservation_SourceObservationId",
                table: "FactProjectLink");

            migrationBuilder.DropForeignKey(
                name: "FK_GeographicArea_GeographicArea_ParentAreaId",
                table: "GeographicArea");

            migrationBuilder.DropForeignKey(
                name: "FK_ImportBatch_SourceDataset_SourceDatasetId",
                table: "ImportBatch");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_ProjectCategory_ProjectCategoryId",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAgency_Agency_AgencyId",
                table: "ProjectAgency");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAgency_Project_ProjectId",
                table: "ProjectAgency");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectAgency_SourceObservation_SourceObservationId",
                table: "ProjectAgency");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCategory_ProjectCategory_ParentCategoryId",
                table: "ProjectCategory");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDocument_Project_ProjectId",
                table: "ProjectDocument");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDocument_SourceDocument_SourceDocumentId",
                table: "ProjectDocument");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDocument_SourceObservation_SourceObservationId",
                table: "ProjectDocument");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocation_GeographicArea_GeographicAreaId",
                table: "ProjectLocation");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocation_LegislativeDistrict_LegislativeDistrictId",
                table: "ProjectLocation");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocation_Project_ProjectId",
                table: "ProjectLocation");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLocation_SourceObservation_SourceObservationId",
                table: "ProjectLocation");

            migrationBuilder.DropForeignKey(
                name: "FK_RawResponse_ImportBatch_ImportBatchId",
                table: "RawResponse");

            migrationBuilder.DropForeignKey(
                name: "FK_RawResponse_RawResponse_PriorRawResponseId",
                table: "RawResponse");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceDataset_DataSource_DataSourceId",
                table: "SourceDataset");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceDocument_DataSource_DataSourceId",
                table: "SourceDocument");

            migrationBuilder.DropForeignKey(
                name: "FK_SourceObservation_RawResponse_RawResponseId",
                table: "SourceObservation");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SourceObservation",
                table: "SourceObservation");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SourceDocument",
                table: "SourceDocument");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SourceDataset",
                table: "SourceDataset");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RawResponse",
                table: "RawResponse");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectLocation",
                table: "ProjectLocation");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectDocument",
                table: "ProjectDocument");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectCategory",
                table: "ProjectCategory");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectAgency",
                table: "ProjectAgency");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Project",
                table: "Project");

            migrationBuilder.DropPrimaryKey(
                name: "PK_LegislativeDistrict",
                table: "LegislativeDistrict");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ImportBatch_Id_SourceDatasetId",
                table: "ImportBatch");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ImportBatch",
                table: "ImportBatch");

            migrationBuilder.DropPrimaryKey(
                name: "PK_GeographicArea",
                table: "GeographicArea");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FactProjectLink",
                table: "FactProjectLink");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FactMatchReview",
                table: "FactMatchReview");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FactAgency",
                table: "FactAgency");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ExternalIdentifier",
                table: "ExternalIdentifier");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DistrictArea",
                table: "DistrictArea");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DataSource",
                table: "DataSource");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DatasetPublication",
                table: "DatasetPublication");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetVersion",
                table: "BudgetVersion");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_BudgetFact_Id_ImportBatchId_BudgetVersionId",
                table: "BudgetFact");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetFact",
                table: "BudgetFact");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Agency",
                table: "Agency");

            migrationBuilder.RenameTable(
                name: "SourceObservation",
                newName: "SourceObservations");

            migrationBuilder.RenameTable(
                name: "SourceDocument",
                newName: "SourceDocuments");

            migrationBuilder.RenameTable(
                name: "SourceDataset",
                newName: "SourceDatasets");

            migrationBuilder.RenameTable(
                name: "RawResponse",
                newName: "RawResponses");

            migrationBuilder.RenameTable(
                name: "ProjectLocation",
                newName: "ProjectLocations");

            migrationBuilder.RenameTable(
                name: "ProjectDocument",
                newName: "ProjectDocuments");

            migrationBuilder.RenameTable(
                name: "ProjectCategory",
                newName: "ProjectCategories");

            migrationBuilder.RenameTable(
                name: "ProjectAgency",
                newName: "ProjectAgencies");

            migrationBuilder.RenameTable(
                name: "Project",
                newName: "Projects");

            migrationBuilder.RenameTable(
                name: "LegislativeDistrict",
                newName: "LegislativeDistricts");

            migrationBuilder.RenameTable(
                name: "ImportBatch",
                newName: "ImportBatches");

            migrationBuilder.RenameTable(
                name: "GeographicArea",
                newName: "GeographicAreas");

            migrationBuilder.RenameTable(
                name: "FactProjectLink",
                newName: "FactProjectLinks");

            migrationBuilder.RenameTable(
                name: "FactMatchReview",
                newName: "FactMatchReviews");

            migrationBuilder.RenameTable(
                name: "FactAgency",
                newName: "FactAgencies");

            migrationBuilder.RenameTable(
                name: "ExternalIdentifier",
                newName: "ExternalIdentifiers");

            migrationBuilder.RenameTable(
                name: "DistrictArea",
                newName: "DistrictAreas");

            migrationBuilder.RenameTable(
                name: "DataSource",
                newName: "DataSources");

            migrationBuilder.RenameTable(
                name: "DatasetPublication",
                newName: "DatasetPublications");

            migrationBuilder.RenameTable(
                name: "BudgetVersion",
                newName: "BudgetVersions");

            migrationBuilder.RenameTable(
                name: "BudgetFact",
                newName: "BudgetFacts");

            migrationBuilder.RenameTable(
                name: "Agency",
                newName: "Agencies");

            migrationBuilder.RenameIndex(
                name: "IX_SourceObservation_RawResponseId",
                table: "SourceObservations",
                newName: "IX_SourceObservations_RawResponseId");

            migrationBuilder.RenameIndex(
                name: "IX_SourceDocument_DataSourceId",
                table: "SourceDocuments",
                newName: "IX_SourceDocuments_DataSourceId");

            migrationBuilder.RenameIndex(
                name: "IX_SourceDataset_DataSourceId_DatasetKey_FiscalYear",
                table: "SourceDatasets",
                newName: "IX_SourceDatasets_DataSourceId_DatasetKey_FiscalYear");

            migrationBuilder.RenameIndex(
                name: "IX_RawResponse_PriorRawResponseId",
                table: "RawResponses",
                newName: "IX_RawResponses_PriorRawResponseId");

            migrationBuilder.RenameIndex(
                name: "IX_RawResponse_ImportBatchId_RequestKey",
                table: "RawResponses",
                newName: "IX_RawResponses_ImportBatchId_RequestKey");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocation_VerificationStatus_Latitude_Longitude",
                table: "ProjectLocations",
                newName: "IX_ProjectLocations_VerificationStatus_Latitude_Longitude");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocation_SourceObservationId",
                table: "ProjectLocations",
                newName: "IX_ProjectLocations_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocation_ProjectId",
                table: "ProjectLocations",
                newName: "IX_ProjectLocations_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocation_LegislativeDistrictId",
                table: "ProjectLocations",
                newName: "IX_ProjectLocations_LegislativeDistrictId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectLocation_GeographicAreaId",
                table: "ProjectLocations",
                newName: "IX_ProjectLocations_GeographicAreaId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectDocument_SourceObservationId",
                table: "ProjectDocuments",
                newName: "IX_ProjectDocuments_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectDocument_SourceDocumentId",
                table: "ProjectDocuments",
                newName: "IX_ProjectDocuments_SourceDocumentId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectDocument_ProjectId_SourceDocumentId",
                table: "ProjectDocuments",
                newName: "IX_ProjectDocuments_ProjectId_SourceDocumentId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectCategory_ParentCategoryId",
                table: "ProjectCategories",
                newName: "IX_ProjectCategories_ParentCategoryId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectAgency_SourceObservationId",
                table: "ProjectAgencies",
                newName: "IX_ProjectAgencies_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectAgency_ProjectId_AgencyId",
                table: "ProjectAgencies",
                newName: "IX_ProjectAgencies_ProjectId_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectAgency_AgencyId",
                table: "ProjectAgencies",
                newName: "IX_ProjectAgencies_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_Project_ProjectCategoryId",
                table: "Projects",
                newName: "IX_Projects_ProjectCategoryId");

            migrationBuilder.RenameIndex(
                name: "IX_ImportBatch_SourceDatasetId_Status_StartedAtUtc",
                table: "ImportBatches",
                newName: "IX_ImportBatches_SourceDatasetId_Status_StartedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_GeographicArea_ParentAreaId_AreaType_Name",
                table: "GeographicAreas",
                newName: "IX_GeographicAreas_ParentAreaId_AreaType_Name");

            migrationBuilder.RenameIndex(
                name: "IX_FactProjectLink_SourceObservationId",
                table: "FactProjectLinks",
                newName: "IX_FactProjectLinks_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_FactProjectLink_ProjectId_DecisionStatus_BudgetFactId",
                table: "FactProjectLinks",
                newName: "IX_FactProjectLinks_ProjectId_DecisionStatus_BudgetFactId");

            migrationBuilder.RenameIndex(
                name: "IX_FactProjectLink_BudgetFactId_DecisionStatus_ProjectId",
                table: "FactProjectLinks",
                newName: "IX_FactProjectLinks_BudgetFactId_DecisionStatus_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_FactMatchReview_FactProjectLinkId",
                table: "FactMatchReviews",
                newName: "IX_FactMatchReviews_FactProjectLinkId");

            migrationBuilder.RenameIndex(
                name: "IX_FactAgency_SourceObservationId",
                table: "FactAgencies",
                newName: "IX_FactAgencies_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_FactAgency_BudgetFactId",
                table: "FactAgencies",
                newName: "IX_FactAgencies_BudgetFactId");

            migrationBuilder.RenameIndex(
                name: "IX_FactAgency_AgencyId_BudgetFactId",
                table: "FactAgencies",
                newName: "IX_FactAgencies_AgencyId_BudgetFactId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifier_ProjectId",
                table: "ExternalIdentifiers",
                newName: "IX_ExternalIdentifiers_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifier_LegislativeDistrictId",
                table: "ExternalIdentifiers",
                newName: "IX_ExternalIdentifiers_LegislativeDistrictId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifier_GeographicAreaId",
                table: "ExternalIdentifiers",
                newName: "IX_ExternalIdentifiers_GeographicAreaId");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifier_DataSourceId_Namespace_ExternalValue",
                table: "ExternalIdentifiers",
                newName: "IX_ExternalIdentifiers_DataSourceId_Namespace_ExternalValue");

            migrationBuilder.RenameIndex(
                name: "IX_ExternalIdentifier_AgencyId",
                table: "ExternalIdentifiers",
                newName: "IX_ExternalIdentifiers_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_DistrictArea_SourceObservationId",
                table: "DistrictAreas",
                newName: "IX_DistrictAreas_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_DistrictArea_LegislativeDistrictId",
                table: "DistrictAreas",
                newName: "IX_DistrictAreas_LegislativeDistrictId");

            migrationBuilder.RenameIndex(
                name: "IX_DistrictArea_GeographicAreaId",
                table: "DistrictAreas",
                newName: "IX_DistrictAreas_GeographicAreaId");

            migrationBuilder.RenameIndex(
                name: "IX_DatasetPublication_ActiveImportBatchId_SourceDatasetId",
                table: "DatasetPublications",
                newName: "IX_DatasetPublications_ActiveImportBatchId_SourceDatasetId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetVersion_FiscalYear_Stage_Reading",
                table: "BudgetVersions",
                newName: "IX_BudgetVersions_FiscalYear_Stage_Reading");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFact_SourceObservationId",
                table: "BudgetFacts",
                newName: "IX_BudgetFacts_SourceObservationId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFact_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                table: "BudgetFacts",
                newName: "IX_BudgetFacts_ParentBudgetFactId_ImportBatchId_BudgetVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFact_ImportBatchId_BudgetVersionId_FactKind",
                table: "BudgetFacts",
                newName: "IX_BudgetFacts_ImportBatchId_BudgetVersionId_FactKind");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetFact_BudgetVersionId",
                table: "BudgetFacts",
                newName: "IX_BudgetFacts_BudgetVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_Agency_ParentAgencyId",
                table: "Agencies",
                newName: "IX_Agencies_ParentAgencyId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SourceObservations",
                table: "SourceObservations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SourceDocuments",
                table: "SourceDocuments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SourceDatasets",
                table: "SourceDatasets",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RawResponses",
                table: "RawResponses",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectLocations",
                table: "ProjectLocations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectDocuments",
                table: "ProjectDocuments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectCategories",
                table: "ProjectCategories",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectAgencies",
                table: "ProjectAgencies",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Projects",
                table: "Projects",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_LegislativeDistricts",
                table: "LegislativeDistricts",
                column: "Id");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ImportBatches_Id_SourceDatasetId",
                table: "ImportBatches",
                columns: new[] { "Id", "SourceDatasetId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_ImportBatches",
                table: "ImportBatches",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_GeographicAreas",
                table: "GeographicAreas",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FactProjectLinks",
                table: "FactProjectLinks",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FactMatchReviews",
                table: "FactMatchReviews",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FactAgencies",
                table: "FactAgencies",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ExternalIdentifiers",
                table: "ExternalIdentifiers",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DistrictAreas",
                table: "DistrictAreas",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DataSources",
                table: "DataSources",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DatasetPublications",
                table: "DatasetPublications",
                column: "SourceDatasetId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetVersions",
                table: "BudgetVersions",
                column: "Id");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_BudgetFacts_Id_ImportBatchId_BudgetVersionId",
                table: "BudgetFacts",
                columns: new[] { "Id", "ImportBatchId", "BudgetVersionId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetFacts",
                table: "BudgetFacts",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Agencies",
                table: "Agencies",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Agencies_Agencies_ParentAgencyId",
                table: "Agencies",
                column: "ParentAgencyId",
                principalTable: "Agencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFacts_BudgetFacts_ParentBudgetFactId_ImportBatchId_BudgetVersionId",
                table: "BudgetFacts",
                columns: new[] { "ParentBudgetFactId", "ImportBatchId", "BudgetVersionId" },
                principalTable: "BudgetFacts",
                principalColumns: new[] { "Id", "ImportBatchId", "BudgetVersionId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFacts_BudgetVersions_BudgetVersionId",
                table: "BudgetFacts",
                column: "BudgetVersionId",
                principalTable: "BudgetVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFacts_ImportBatches_ImportBatchId",
                table: "BudgetFacts",
                column: "ImportBatchId",
                principalTable: "ImportBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetFacts_SourceObservations_SourceObservationId",
                table: "BudgetFacts",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetCoverage_BudgetVersions_BudgetVersionId",
                table: "DatasetCoverage",
                column: "BudgetVersionId",
                principalTable: "BudgetVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetCoverage_ImportBatches_ImportBatchId",
                table: "DatasetCoverage",
                column: "ImportBatchId",
                principalTable: "ImportBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetPublications_ImportBatches_ActiveImportBatchId_SourceDatasetId",
                table: "DatasetPublications",
                columns: new[] { "ActiveImportBatchId", "SourceDatasetId" },
                principalTable: "ImportBatches",
                principalColumns: new[] { "Id", "SourceDatasetId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DatasetPublications_SourceDatasets_SourceDatasetId",
                table: "DatasetPublications",
                column: "SourceDatasetId",
                principalTable: "SourceDatasets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DataSyncHistory_ImportBatches_ImportBatchId_SourceDatasetId",
                table: "DataSyncHistory",
                columns: new[] { "ImportBatchId", "SourceDatasetId" },
                principalTable: "ImportBatches",
                principalColumns: new[] { "Id", "SourceDatasetId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DataSyncHistory_SourceDatasets_SourceDatasetId",
                table: "DataSyncHistory",
                column: "SourceDatasetId",
                principalTable: "SourceDatasets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DistrictAreas_GeographicAreas_GeographicAreaId",
                table: "DistrictAreas",
                column: "GeographicAreaId",
                principalTable: "GeographicAreas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DistrictAreas_LegislativeDistricts_LegislativeDistrictId",
                table: "DistrictAreas",
                column: "LegislativeDistrictId",
                principalTable: "LegislativeDistricts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DistrictAreas_SourceObservations_SourceObservationId",
                table: "DistrictAreas",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifiers_Agencies_AgencyId",
                table: "ExternalIdentifiers",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifiers_DataSources_DataSourceId",
                table: "ExternalIdentifiers",
                column: "DataSourceId",
                principalTable: "DataSources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifiers_GeographicAreas_GeographicAreaId",
                table: "ExternalIdentifiers",
                column: "GeographicAreaId",
                principalTable: "GeographicAreas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifiers_LegislativeDistricts_LegislativeDistrictId",
                table: "ExternalIdentifiers",
                column: "LegislativeDistrictId",
                principalTable: "LegislativeDistricts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExternalIdentifiers_Projects_ProjectId",
                table: "ExternalIdentifiers",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactAgencies_Agencies_AgencyId",
                table: "FactAgencies",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactAgencies_BudgetFacts_BudgetFactId",
                table: "FactAgencies",
                column: "BudgetFactId",
                principalTable: "BudgetFacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactAgencies_SourceObservations_SourceObservationId",
                table: "FactAgencies",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactEvidence_BudgetFacts_BudgetFactId",
                table: "FactEvidence",
                column: "BudgetFactId",
                principalTable: "BudgetFacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactEvidence_SourceDocuments_SourceDocumentId",
                table: "FactEvidence",
                column: "SourceDocumentId",
                principalTable: "SourceDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactEvidence_SourceObservations_SourceObservationId",
                table: "FactEvidence",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactMatchReviews_FactProjectLinks_FactProjectLinkId",
                table: "FactMatchReviews",
                column: "FactProjectLinkId",
                principalTable: "FactProjectLinks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactProjectLinks_BudgetFacts_BudgetFactId",
                table: "FactProjectLinks",
                column: "BudgetFactId",
                principalTable: "BudgetFacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactProjectLinks_Projects_ProjectId",
                table: "FactProjectLinks",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FactProjectLinks_SourceObservations_SourceObservationId",
                table: "FactProjectLinks",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GeographicAreas_GeographicAreas_ParentAreaId",
                table: "GeographicAreas",
                column: "ParentAreaId",
                principalTable: "GeographicAreas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ImportBatches_SourceDatasets_SourceDatasetId",
                table: "ImportBatches",
                column: "SourceDatasetId",
                principalTable: "SourceDatasets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAgencies_Agencies_AgencyId",
                table: "ProjectAgencies",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAgencies_Projects_ProjectId",
                table: "ProjectAgencies",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectAgencies_SourceObservations_SourceObservationId",
                table: "ProjectAgencies",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCategories_ProjectCategories_ParentCategoryId",
                table: "ProjectCategories",
                column: "ParentCategoryId",
                principalTable: "ProjectCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDocuments_Projects_ProjectId",
                table: "ProjectDocuments",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDocuments_SourceDocuments_SourceDocumentId",
                table: "ProjectDocuments",
                column: "SourceDocumentId",
                principalTable: "SourceDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDocuments_SourceObservations_SourceObservationId",
                table: "ProjectDocuments",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocations_GeographicAreas_GeographicAreaId",
                table: "ProjectLocations",
                column: "GeographicAreaId",
                principalTable: "GeographicAreas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocations_LegislativeDistricts_LegislativeDistrictId",
                table: "ProjectLocations",
                column: "LegislativeDistrictId",
                principalTable: "LegislativeDistricts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocations_Projects_ProjectId",
                table: "ProjectLocations",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLocations_SourceObservations_SourceObservationId",
                table: "ProjectLocations",
                column: "SourceObservationId",
                principalTable: "SourceObservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_ProjectCategories_ProjectCategoryId",
                table: "Projects",
                column: "ProjectCategoryId",
                principalTable: "ProjectCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RawResponses_ImportBatches_ImportBatchId",
                table: "RawResponses",
                column: "ImportBatchId",
                principalTable: "ImportBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RawResponses_RawResponses_PriorRawResponseId",
                table: "RawResponses",
                column: "PriorRawResponseId",
                principalTable: "RawResponses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceDatasets_DataSources_DataSourceId",
                table: "SourceDatasets",
                column: "DataSourceId",
                principalTable: "DataSources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceDocuments_DataSources_DataSourceId",
                table: "SourceDocuments",
                column: "DataSourceId",
                principalTable: "DataSources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SourceObservations_RawResponses_RawResponseId",
                table: "SourceObservations",
                column: "RawResponseId",
                principalTable: "RawResponses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
