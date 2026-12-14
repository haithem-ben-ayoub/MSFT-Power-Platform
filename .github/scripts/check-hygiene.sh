#!/usr/bin/env bash
# Repository hygiene gate.
#
# Fails when a tracked file (or each file given as an argument):
#   1. lives under a build/IDE output folder (bin/, obj/, .vs/);
#   2. has a binary or packaged-artifact extension that must not be committed;
#   3. is larger than MAX_FILE_BYTES;
#   4. contains a concrete Dataverse, SharePoint or tenant host name
#      (placeholders such as https://<org>.crm.dynamics.com are accepted);
#   5. contains an e-mail address outside the allow-listed example domains.
#
# Usage: check-hygiene.sh [file ...]   (default: every file tracked by git)
set -euo pipefail

MAX_FILE_BYTES=$((5 * 1024 * 1024))
FORBIDDEN_DIR_REGEX='(^|/)(bin|obj|\.vs)/'
FORBIDDEN_EXT_REGEX='\.(zip|exe|dll|pdb|suo|msapp|pptx|docx|xlsx|snk|pfx|nupkg|mp4)$'
HOST_REGEX='[A-Za-z0-9-]+\.(crm[0-9]*\.dynamics\.com|sharepoint\.com|onmicrosoft\.com)'
EMAIL_REGEX='[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}'
EMAIL_ALLOW_REGEX='@(example\.(com|org|net)|contoso\.com|fabrikam\.com)$'
SELF='.github/scripts/check-hygiene.sh'

if [[ $# -gt 0 ]]; then
  files=("$@")
else
  mapfile -t files < <(git ls-files)
fi

failures=0
fail() {
  echo "::error file=$1::$2"
  failures=$((failures + 1))
}

for file in "${files[@]}"; do
  [[ -f "$file" ]] || continue

  if [[ "$file" =~ $FORBIDDEN_DIR_REGEX ]]; then
    fail "$file" "build or IDE output must not be committed"
  fi

  if [[ "${file,,}" =~ $FORBIDDEN_EXT_REGEX ]]; then
    fail "$file" "binary or packaged artifact must not be committed (link to the official source instead)"
  fi

  size=$(wc -c < "$file")
  if (( size > MAX_FILE_BYTES )); then
    fail "$file" "file is ${size} bytes (limit ${MAX_FILE_BYTES})"
  fi

  [[ "$file" == "$SELF" ]] && continue
  # Only scan text files.
  grep -Iq . "$file" 2>/dev/null || continue

  while IFS= read -r host; do
    fail "$file" "concrete environment host '${host}' (use a placeholder such as <org>.crm.dynamics.com)"
  done < <(grep -oE "$HOST_REGEX" "$file" | sort -u)

  while IFS= read -r email; do
    if [[ ! "${email,,}" =~ $EMAIL_ALLOW_REGEX ]]; then
      fail "$file" "e-mail address '${email}' (use an example.com address)"
    fi
  done < <(grep -oE "$EMAIL_REGEX" "$file" | sort -u)
done

if (( failures > 0 )); then
  echo "Hygiene check failed: ${failures} problem(s)." >&2
  exit 1
fi

echo "Hygiene check passed (${#files[@]} files)."
