-- Safe in-place upgrade script for an EXISTING Supabase POC 1-4 database.
-- Run this in Supabase SQL Editor to align existing tables with CustomerPetPortal.API
-- without dropping existing customer, pet, quote, policy, or claim rows.

BEGIN;

-- 1. Customers: add CreatedDate if missing
ALTER TABLE "Customers"
    ADD COLUMN IF NOT EXISTS "CreatedDate" timestamp with time zone NOT NULL DEFAULT NOW();

-- 2. Addresses: add IsPrimary and FK to Customers if missing
ALTER TABLE "Addresses"
    ADD COLUMN IF NOT EXISTS "IsPrimary" boolean NOT NULL DEFAULT true;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'FK_Addresses_Customers_CustomerId'
    ) THEN
        ALTER TABLE "Addresses"
            ADD CONSTRAINT "FK_Addresses_Customers_CustomerId"
            FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("CustomerId") ON DELETE CASCADE;
    END IF;
END $$;

-- 3. Users: link nullable CustomerId and CreatedDate
ALTER TABLE "Users"
    ADD COLUMN IF NOT EXISTS "CustomerId" integer NULL,
    ADD COLUMN IF NOT EXISTS "CreatedDate" timestamp with time zone NOT NULL DEFAULT NOW();

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'FK_Users_Customers_CustomerId'
    ) THEN
        ALTER TABLE "Users"
            ADD CONSTRAINT "FK_Users_Customers_CustomerId"
            FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("CustomerId") ON DELETE SET NULL;
    END IF;
END $$;

-- 4. QuoteCoverages & PolicyCoverages: align merged columns
ALTER TABLE "QuoteCoverages"
    ADD COLUMN IF NOT EXISTS "CoverageType" character varying(100) NOT NULL DEFAULT 'Comprehensive';

ALTER TABLE "PolicyCoverages"
    ADD COLUMN IF NOT EXISTS "Wellness" boolean NOT NULL DEFAULT false;

-- 5. Policies & PolicyTransactions: add CreatedDate
ALTER TABLE "Policies"
    ADD COLUMN IF NOT EXISTS "CreatedDate" timestamp with time zone NOT NULL DEFAULT NOW();

ALTER TABLE "PolicyTransactions"
    ADD COLUMN IF NOT EXISTS "CreatedDate" timestamp with time zone NOT NULL DEFAULT NOW();

-- 6. Make legacy denormalized columns on Quotes & Policies nullable so normalized inserts succeed
DO $$
DECLARE
    col text;
BEGIN
    FOREACH col IN ARRAY ARRAY[
        'CustomerName','CustomerEmail','CustomerPhone','PetName','PetType','Breed','Age',
        'CoverageType','AnnualLimit','Deductible','ReimbursementPct'
    ]
    LOOP
        IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'Quotes' AND column_name = col
        ) THEN
            EXECUTE format('ALTER TABLE "Quotes" ALTER COLUMN %I DROP NOT NULL', col);
        END IF;
    END LOOP;

    FOREACH col IN ARRAY ARRAY[
        'QuoteNumber','CustomerRef','CustomerName','CustomerEmail','CustomerPhone','PetRef',
        'Age','PetName','PetType','Breed','Coverage','AnnualLimit','Deductible','ReimbursementPercentage'
    ]
    LOOP
        IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'Policies' AND column_name = col
        ) THEN
            EXECUTE format('ALTER TABLE "Policies" ALTER COLUMN %I DROP NOT NULL', col);
        END IF;
    END LOOP;
END $$;

COMMIT;
