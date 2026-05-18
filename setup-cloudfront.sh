#!/bin/bash
set -e

BUCKET="lms-blazor"
S3_WEBSITE_ORIGIN="lms-blazor.s3-website.eu-central-1.amazonaws.com"
API_ORIGIN=""
REGION="us-east-1"   # CloudFront API is always us-east-1

CSP="default-src 'self'; script-src 'self' 'wasm-unsafe-eval' 'unsafe-eval' https://cdn.jsdelivr.net; style-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com; font-src 'self' https://cdnjs.cloudflare.com; img-src 'self' data: blob:; connect-src 'self' ${API_ORIGIN}; worker-src blob:; frame-ancestors 'none';"

echo "==> Creating CloudFront Response Headers Policy..."
HEADERS_POLICY_ID=$(aws cloudfront create-response-headers-policy \
  --region "$REGION" \
  --response-headers-policy-config "{
    \"Name\": \"lms-security-headers\",
    \"Comment\": \"Security headers for LMS Blazor WASM\",
    \"SecurityHeadersConfig\": {
      \"StrictTransportSecurity\": {
        \"Override\": true,
        \"AccessControlMaxAgeSec\": 31536000,
        \"IncludeSubdomains\": false,
        \"Preload\": false
      },
      \"ContentTypeOptions\": {
        \"Override\": true
      },
      \"FrameOptions\": {
        \"FrameOption\": \"DENY\",
        \"Override\": true
      },
      \"ReferrerPolicy\": {
        \"ReferrerPolicy\": \"strict-origin-when-cross-origin\",
        \"Override\": true
      },
      \"XSSProtection\": {
        \"Protection\": true,
        \"ModeBlock\": true,
        \"Override\": true
      }
    },
    \"CustomHeadersConfig\": {
      \"Quantity\": 2,
      \"Items\": [
        {
          \"Header\": \"Cross-Origin-Opener-Policy\",
          \"Value\": \"same-origin\",
          \"Override\": true
        },
        {
          \"Header\": \"Content-Security-Policy\",
          \"Value\": \"${CSP}\",
          \"Override\": true
        }
      ]
    }
  }" \
  --query 'ResponseHeadersPolicy.Id' --output text)

echo "Response Headers Policy ID: $HEADERS_POLICY_ID"

echo "==> Creating CloudFront distribution..."
DISTRIBUTION=$(aws cloudfront create-distribution \
  --region "$REGION" \
  --distribution-config "{
    \"CallerReference\": \"lms-blazor-$(date +%s)\",
    \"Comment\": \"LMS Blazor WASM - HTTPS with security headers\",
    \"Enabled\": true,
    \"PriceClass\": \"PriceClass_100\",
    \"DefaultRootObject\": \"index.html\",
    \"Origins\": {
      \"Quantity\": 1,
      \"Items\": [{
        \"Id\": \"lms-s3-website\",
        \"DomainName\": \"${S3_WEBSITE_ORIGIN}\",
        \"CustomOriginConfig\": {
          \"HTTPPort\": 80,
          \"HTTPSPort\": 443,
          \"OriginProtocolPolicy\": \"http-only\",
          \"OriginSSLProtocols\": {\"Quantity\": 1, \"Items\": [\"TLSv1.2\"]}
        }
      }]
    },
    \"DefaultCacheBehavior\": {
      \"TargetOriginId\": \"lms-s3-website\",
      \"ViewerProtocolPolicy\": \"redirect-to-https\",
      \"AllowedMethods\": {\"Quantity\": 2, \"Items\": [\"GET\", \"HEAD\"]},
      \"CachedMethods\": {\"Quantity\": 2, \"Items\": [\"GET\", \"HEAD\"]},
      \"Compress\": true,
      \"ForwardedValues\": {
        \"QueryString\": false,
        \"Cookies\": {\"Forward\": \"none\"},
        \"Headers\": {\"Quantity\": 0},
        \"QueryStringCacheKeys\": {\"Quantity\": 0}
      },
      \"MinTTL\": 0,
      \"DefaultTTL\": 86400,
      \"MaxTTL\": 31536000,
      \"ResponseHeadersPolicyId\": \"${HEADERS_POLICY_ID}\"
    },
    \"CustomErrorResponses\": {
      \"Quantity\": 1,
      \"Items\": [{
        \"ErrorCode\": 404,
        \"ResponsePagePath\": \"/index.html\",
        \"ResponseCode\": \"200\",
        \"ErrorCachingMinTTL\": 0
      }]
    },
    \"HttpVersion\": \"http2and3\",
    \"IsIPV6Enabled\": true
  }")

DISTRIBUTION_ID=$(echo "$DISTRIBUTION" | python3 -c "import sys,json; d=json.load(sys.stdin); print(d['Distribution']['Id'])")
DISTRIBUTION_DOMAIN=$(echo "$DISTRIBUTION" | python3 -c "import sys,json; d=json.load(sys.stdin); print(d['Distribution']['DomainName'])")

echo ""
echo "=========================================="
echo " CloudFront Distribution yaradıldı!"
echo "=========================================="
echo " Distribution ID : $DISTRIBUTION_ID"
echo " CloudFront URL  : https://$DISTRIBUTION_DOMAIN"
echo ""
echo " Növbəti addımlar:"
echo " 1. GitHub → Settings → Secrets → Actions"
echo "    CLOUDFRONT_DISTRIBUTION_ID = $DISTRIBUTION_ID"
echo " 2. deploy-s3.sh üçün:"
echo "    DISTRIBUTION_ID=$DISTRIBUTION_ID bash deploy-s3.sh"
echo ""
echo " NOT: CloudFront-un deploy olması 10-15 dəqiqə çəkə bilər."
echo "=========================================="
