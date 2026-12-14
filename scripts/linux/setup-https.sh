#!/bin/bash
# scripts/linux/setup-https.sh

# Get absolute path of this script's directory
DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" >/dev/null 2>&1 && pwd )"
PROJECT_ROOT="$(dirname "$(dirname "$DIR")")"
CERT_DIR="$PROJECT_ROOT/scripts/certs"
CERT_PATH="$CERT_DIR/lha-dev.pfx"
CERT_CRT_PATH="$CERT_DIR/lha-dev.crt"
CERT_PASSWORD="cryptic_password_LHA_2026"
SSL_CERT_DIR_VALUE="$HOME/.aspnet/dev-certs/trust:/usr/lib/ssl/certs"
BASHRC_PATH="$HOME/.bashrc"

echo "=========================================================="
echo "   LHA HTTPS Certificate Setup & Trust for Linux"
echo "=========================================================="

mkdir -p "$CERT_DIR"

if ! command -v dotnet &> /dev/null
then
    echo "Error: dotnet command not found. Please install .NET SDK."
    exit 1
fi

# 1. Trust and export the current user's dev certificate
echo "--> Trusting and exporting the current dev certificate..."
export SSL_CERT_DIR="$SSL_CERT_DIR_VALUE"
dotnet dev-certs https --export-path "$CERT_PATH" --password "$CERT_PASSWORD" --trust

# Persist the OpenSSL trust directory for future Bash terminals.
SSL_CERT_DIR_EXPORT='export SSL_CERT_DIR="$HOME/.aspnet/dev-certs/trust:/usr/lib/ssl/certs"'
if ! grep -Fqx "$SSL_CERT_DIR_EXPORT" "$BASHRC_PATH" 2>/dev/null; then
    printf '\n# ASP.NET Core development certificate trust\n%s\n' "$SSL_CERT_DIR_EXPORT" >> "$BASHRC_PATH"
fi

# 2. Extract public certificate for Linux Trust Store (.crt)
echo "--> Extracting public certificate to PEM format..."
openssl pkcs12 -in "$CERT_PATH" -clcerts -nokeys -out "$CERT_CRT_PATH" -password "pass:$CERT_PASSWORD"

# 3. Trust the certificate (requires sudo)
if [ -d "/usr/local/share/ca-certificates" ]; then
    echo "--> Adding certificate to System Trust Store (requires sudo)..."
    sudo cp "$CERT_CRT_PATH" /usr/local/share/ca-certificates/lha-dev.crt
    sudo update-ca-certificates
    echo "--> Certificate trusted by OS."
else
    echo "Warning: /usr/local/share/ca-certificates not found. Skipping OS trust."
fi

# 4. Create an optional helper for the current terminal
cat <<EOF > "$PROJECT_ROOT/scripts/.env.https"
export SSL_CERT_DIR="$SSL_CERT_DIR_VALUE"
EOF

echo "----------------------------------------------------------"
echo "SUCCESS: Certificate is ready and trusted."
echo "Path: $CERT_PATH"
echo "----------------------------------------------------------"
echo ""
echo "New Bash terminals will load SSL_CERT_DIR automatically."
echo "For terminals that are already open, run:"
echo "    source ~/.bashrc"
echo "Or, for this project only, run:"
echo "    source ./scripts/.env.https"
echo ""
echo "Then restart running apps; new dotnet run commands use the trusted dev certificate."
echo "=========================================================="
