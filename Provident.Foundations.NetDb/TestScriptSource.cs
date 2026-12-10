namespace Provident.Foundations.NetDb;

/// <summary>
/// Provides a representative SQL script used to exercise the database library.
/// </summary>
public static class TestScriptSource
{
    /// <summary>
    /// Gets the representative SQL script used to create tables, constraints and indexes.
    /// </summary>
    public const string SQL = """
                              CREATE TABLE audience_version_statuses
                              (
                                    id                                                      INTEGER   IDENTITY,
                                    name                                                    STRING,
                                    description                                             STRING,
                                    is_active                                               BOOLEAN default true                    NOT NULL
                              ); 
                                alter table audience_version_statuses add constraint audience_version_statuses_pk primary key (id);

                             CREATE TABLE audience_versions
                             (
                                 id                                                        INTEGER   IDENTITY,
                                 audience_id                                               INT                                   NOT NULL,
                                 audience_type_id                                          INTEGER,
                                 account_id                                                INTEGER,
                                 name                                                      STRING,
                                 added_utc                                                 DATETIME                                 NOT NULL,
                                 pii_email                                                 BOOLEAN,
                                 pii_email_hash                                            BOOL,
                                 pii_phone                                                 BIT,
                                 audience_version_status_id                                INTEGER                                   NOT NULL,
                                 prospects_available                                       INTEGER,
                                 require_vehicle_active_shopper_behavior                   boolean,
                                 min_vehicle_active_shopper_score                          INTEGER DEFAULT 1                         NOT NULL,
                                 max_vehicle_active_shopper_score                          INTEGER default 100                       NOT NULL,
                                 min_last_seen_online_days                                 INTEGER default 1                         NOT NULL,
                                 max_last_seen_online_days                                 INTEGER default 90                        NOT NULL,
                                 prospect_count_start_utc                                  datetime,
                                 prospect_count_end_utc                                    datetime,
                                 min_last_purchase_months                                  INTEGER default 0                         NOT NULL,
                                 max_last_purchase_months                                  INTEGER default 120                       NOT NULL,
                                 min_last_service_months                                   INTEGER default 0                         NOT NULL,
                                 max_last_service_months                                   INTEGER default 120                       NOT NULL,
                                 honor_phone_dnc                                           boolean default false                     NOT NULL,
                                 honor_email_dnc                                           boolean default false                     NOT NULL,
                                 last_purchased                                            boolean,
                                 last_serviced                                             boolean,
                                 filter_by_vehicle_active_shopper_score                    boolean                                   NOT NULL,
                                 filter_by_online_activity                                 boolean                                   NOT NULL,
                                 modified_utc                                              DATETIME,
                                 prospect_count_stage_id                                   INTEGER default 0                         NOT NULL,
                                 require_in_market_behavior                                boolean,
                                 filter_by_in_market_new_vehicle_score                     boolean default false                     NOT NULL,
                                 min_in_market_new_vehicle_score                           INTEGER default 10                        NOT NULL,
                                 max_in_market_new_vehicle_score                           INTEGER default 100                       NOT NULL,
                                 filter_by_in_market_used_vehicle_score                    boolean default false                     NOT NULL,
                                 min_in_market_used_vehicle_score                          INTEGER default 10                        NOT NULL,
                                 max_in_market_used_vehicle_score                          INTEGER default 100                       NOT NULL,
                                 filter_by_in_market_auto_parts_score                      boolean default false                     NOT NULL,
                                 min_in_market_auto_parts_score                            INTEGER default 10                        NOT NULL,
                                 max_in_market_auto_parts_score                            INTEGER default 100                       NOT NULL,
                                 filter_by_in_market_finance_score                         boolean default false                     NOT NULL,
                                 min_in_market_finance_score                               INTEGER default 10                        NOT NULL,
                                 max_in_market_finance_score                               INTEGER default 100                       NOT NULL,
                                 filter_by_in_market_insurance_score                       boolean default false                     NOT NULL,
                                 min_in_market_insurance_score                             INTEGER default 10                        NOT NULL,
                                 max_in_market_insurance_score                             INTEGER default 100                       NOT NULL,
                                 require_current_vehicle                                   boolean,
                                 filter_by_last_purchase_months                            boolean default false                     NOT NULL,
                                 filter_by_last_service_months                             boolean default false                     NOT NULL,
                                 activation_type_id                                        INTEGER                                   NOT NULL,
                                 active_shopper_type_id                                    INTEGER                                   NOT NULL,
                                 require_vehicle_parts_and_service_active_shopper_behavior boolean,
                                 filter_by_last_seen_parts_and_service_activity            boolean default false                     NOT NULL,
                                 min_last_seen_parts_and_service_days                      INTEGER default 1                         NOT NULL,
                                 max_last_seen_parts_and_service_days                      INTEGER default 120                       NOT NULL,
                                 min_months_remaining_on_lease                             INTEGER default 1                         NOT NULL,
                                 max_months_remaining_on_lease                             INTEGER default 84                        NOT NULL,
                                 min_monthly_lease_payment_amount                          INTEGER default 1                         NOT NULL,
                                 max_monthly_lease_payment_amount                          INTEGER default 3000                      NOT NULL,
                                 min_months_remaining_on_purchase                          INTEGER default 1                         NOT NULL,
                                 max_months_remaining_on_purchase                          INTEGER default 84                        NOT NULL,
                                 min_monthly_purchase_payment_amount                       INTEGER default 1                         NOT NULL,
                                 max_monthly_purchase_payment_amount                       INTEGER default 3000                      NOT NULL,
                                 require_first_party_website_visit                         boolean,
                                 filter_by_last_seen_date_on_first_party_website           boolean default false                     NOT NULL,
                                 min_last_seen_date_on_first_party_website_days            INTEGER default 1                         NOT NULL,
                                 max_last_seen_date_on_first_party_website_days            INTEGER default 120                       NOT NULL,
                                 recount_utc                                               datetime,
                                 dealer_vehicle_sources_type_id                            INTEGER,
                                 require_lease_payment_details                             boolean,
                                 require_finance_payment_details                           boolean,
                                 filter_by_vehicle_sales_in_market_score                   boolean,
                                 min_vehicle_sales_in_market_score                         INTEGER default 0                         NOT NULL,
                                 max_vehicle_sales_in_market_score                         INTEGER default 100                       NOT NULL,
                                 is_in_market_for_vehicle_lease                            boolean default false                     NOT NULL,
                                 is_in_market_for_vehicle_finance                          boolean default false                     NOT NULL,
                                 has_recently_purchased_vehicle                            boolean default false                     NOT NULL,
                                 industry_id                                               INTEGER default 10                        NOT NULL,
                                 audience_version_geo_filter_type_id                       INTEGER default 10                        NOT NULL,
                                 require_home_service_and_service_active_shopper_behavior  boolean,
                                 filter_by_last_seen_home_service_activity                 boolean default false                     NOT NULL,
                                 min_last_seen_home_service_days                           INTEGER default 1                         NOT NULL,
                                 max_last_seen_home_service_days                           INTEGER default 120                       NOT NULL,
                                 last_center_zip_code                                      varchar,
                                 last_radius_in_miles                                      INTEGER,
                                 pii_exclude_po_boxes                                      boolean default false                     NOT NULL,
                                 connector_id                                              INTEGER,
                                 filter_by_excluded_last_purchase_months                   boolean default false                     NOT NULL,
                                 min_excluded_last_purchase_months                         INTEGER default 0                         NOT NULL,
                                 max_excluded_last_purchase_months                         INTEGER default 0                         NOT NULL,
                                 filter_by_excluded_last_service_months                    boolean default false                     NOT NULL,
                                 min_excluded_last_service_months                          INTEGER default 0                         NOT NULL,
                                 max_excluded_last_service_months                          INTEGER default 0                         NOT NULL,
                                 require_crm_lead                                          boolean,
                                 filter_by_crm_lead_date                                   boolean default false                     NOT NULL,
                                 crm_lead_date_type                                        STRING default 'days' NOT NULL,
                                 max_crm_lead                                              INTEGER default 0                         NOT NULL,
                                 min_crm_lead                                              INTEGER default 0                         NOT NULL,
                                 optimized_list_id                                         INTEGER,
                                 audience_source_id                                        INTEGER default 10                        NOT NULL
                             );
                               
                             comment on column audience_builder.audience_versions.filter_by_in_market_new_vehicle_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.min_in_market_new_vehicle_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.max_in_market_new_vehicle_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.filter_by_in_market_used_vehicle_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.min_in_market_used_vehicle_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.max_in_market_used_vehicle_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.filter_by_in_market_auto_parts_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.min_in_market_auto_parts_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.max_in_market_auto_parts_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.filter_by_in_market_finance_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.min_in_market_finance_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.max_in_market_finance_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.filter_by_in_market_insurance_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.min_in_market_insurance_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             comment on column audience_builder.audience_versions.max_in_market_insurance_score is 'No longer in use because person_market_indicators (v1) is deprecated';
                             
                             
                             CREATE INDEX audience_versions_audience_id_idx
                                 on audience_versions (audience_id);
                             
                             create index audience_versions_audience_version_status_id_idx
                                 on audience_versions (audience_version_status_id);
                             
                             create index audience_versions_modified_utc_index
                                 on AUDIENCE_versions (modified_utc)
                             
                             ALTER TABLE audience_versions ADD 
                                 CONSTRAINT fk_audience_versions_audience_version_statuses
                                     FOREIGN KEY (audience_version_status_id)
                                     REFERENCES audience_version_statuses (id)
                             
                             """;
}