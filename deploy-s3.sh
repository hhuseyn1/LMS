#!/bin/bash
set -e

BUCKET="lms-blazor"
REGION="eu-central-1"
PUBLISH_DIR="./LMS.Admin/bin/Release/net10.0/publish/wwwroot"

echo "==> Building Blazor WASM..."
dotnet publish LMS.Admin/LMS.Admin.csproj -c Release

echo "==> Syncing to S3 (excluding compressed variants)..."
aws s3 sync "$PUBLISH_DIR" "s3://$BUCKET" \
  --region "$REGION" \
  --exclude "*.gz" \
  --exclude "*.br" \
  --delete

echo "==> Fixing Content-Type for ALL CSS files..."
find "$PUBLISH_DIR" -name "*.css" ! -name "*.gz" ! -name "*.br" | while read -r f; do
  key="${f#$PUBLISH_DIR/}"
  aws s3 cp "$f" "s3://$BUCKET/$key" \
    --content-type "text/css" --metadata-directive REPLACE --region "$REGION"
done

echo "==> Fixing Content-Type for ALL JS files..."
find "$PUBLISH_DIR" -name "*.js" ! -name "*.gz" ! -name "*.br" | while read -r f; do
  key="${f#$PUBLISH_DIR/}"
  aws s3 cp "$f" "s3://$BUCKET/$key" \
    --content-type "application/javascript" --metadata-directive REPLACE --region "$REGION"
done

echo "==> Fixing Content-Type for WASM files..."
find "$PUBLISH_DIR/_framework" -name "*.wasm" | while read -r f; do
  key="${f#$PUBLISH_DIR/}"
  aws s3 cp "$f" "s3://$BUCKET/$key" \
    --content-type "application/wasm" --metadata-directive REPLACE --region "$REGION"
done

echo "==> Fixing Content-Type for font files..."
find "$PUBLISH_DIR" -name "*.woff2" ! -name "*.gz" | while read -r f; do
  key="${f#$PUBLISH_DIR/}"
  aws s3 cp "$f" "s3://$BUCKET/$key" \
    --content-type "font/woff2" --metadata-directive REPLACE --region "$REGION"
done

find "$PUBLISH_DIR" -name "*.woff" ! -name "*.gz" | while read -r f; do
  key="${f#$PUBLISH_DIR/}"
  aws s3 cp "$f" "s3://$BUCKET/$key" \
    --content-type "font/woff" --metadata-directive REPLACE --region "$REGION"
done

echo "==> Fixing Content-Type for SVG files..."
find "$PUBLISH_DIR" -name "*.svg" ! -name "*.gz" ! -name "*.br" | while read -r f; do
  key="${f#$PUBLISH_DIR/}"
  aws s3 cp "$f" "s3://$BUCKET/$key" \
    --content-type "image/svg+xml" --metadata-directive REPLACE --region "$REGION"
done

echo "==> Setting no-cache for index.html..."
aws s3 cp "$PUBLISH_DIR/index.html" "s3://$BUCKET/index.html" \
  --content-type "text/html" \
  --cache-control "no-store, no-cache, must-revalidate" \
  --metadata-directive REPLACE --region "$REGION"

if [ -n "$DISTRIBUTION_ID" ]; then
  echo "==> Invalidating CloudFront cache..."
  aws cloudfront create-invalidation \
    --distribution-id "$DISTRIBUTION_ID" \
    --paths "/*"
  echo "Invalidation submitted. Cache clears in ~1-2 minutes."
fi

echo ""
echo "Deploy complete!"
if [ -n "$DISTRIBUTION_ID" ]; then
  echo "URL: https://$(aws cloudfront get-distribution --id "$DISTRIBUTION_ID" --query 'Distribution.DomainName' --output text)"
else
  echo "URL: http://$BUCKET.s3-website.$REGION.amazonaws.com"
  echo "TIP: CloudFront qurmaq üçün: bash setup-cloudfront.sh"
fi
