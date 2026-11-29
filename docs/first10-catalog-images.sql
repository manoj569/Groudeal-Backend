START TRANSACTION;
CREATE TABLE catalog_images (
    "Id" uuid NOT NULL,
    "SellerId" uuid,
    "ProductId" uuid,
    "CategoryId" uuid,
    "Kind" character varying(16) NOT NULL,
    "SortOrder" integer NOT NULL,
    "StorageKey" character varying(40) NOT NULL,
    "AltText" character varying(200) NOT NULL,
    "Width" integer NOT NULL,
    "Height" integer NOT NULL,
    "ByteLength" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_catalog_images" PRIMARY KEY ("Id"),
    CONSTRAINT ck_image_bounds CHECK ("SortOrder" BETWEEN 0 AND 9 AND "Width" BETWEEN 1 AND 4096 AND "Height" BETWEEN 1 AND 4096 AND "ByteLength" BETWEEN 1 AND 2097152),
    CONSTRAINT ck_image_owner CHECK (("Kind" = 'product' AND "SellerId" IS NOT NULL AND "ProductId" IS NOT NULL AND "CategoryId" IS NULL) OR ("Kind" IN ('logo','banner') AND "SellerId" IS NOT NULL AND "ProductId" IS NULL AND "CategoryId" IS NULL) OR ("Kind" = 'category' AND "CategoryId" IS NOT NULL AND "SellerId" IS NULL AND "ProductId" IS NULL)),
    CONSTRAINT "FK_catalog_images_categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES categories ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_catalog_images_products_SellerId_ProductId" FOREIGN KEY ("SellerId", "ProductId") REFERENCES products ("SellerId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_catalog_images_sellers_SellerId" FOREIGN KEY ("SellerId") REFERENCES sellers ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_catalog_images_CategoryId" ON catalog_images ("CategoryId") WHERE "IsActive" AND "Kind" = 'category';

CREATE UNIQUE INDEX "IX_catalog_images_ProductId_SortOrder" ON catalog_images ("ProductId", "SortOrder") WHERE "IsActive" AND "Kind" = 'product';

CREATE UNIQUE INDEX "IX_catalog_images_SellerId_Kind" ON catalog_images ("SellerId", "Kind") WHERE "IsActive" AND "ProductId" IS NULL AND "CategoryId" IS NULL;

CREATE INDEX "IX_catalog_images_SellerId_ProductId" ON catalog_images ("SellerId", "ProductId");

CREATE UNIQUE INDEX "IX_catalog_images_StorageKey" ON catalog_images ("StorageKey");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261128121142_AddCatalogImages', '10.0.14');

COMMIT;
