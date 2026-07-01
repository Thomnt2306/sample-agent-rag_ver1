"""
patch_server.py
---------------
Script tự động thêm tool ask_documents vào dms-mcp server.

Chạy từ thư mục src/dms-mcp/:
    python patch_server.py

Script sẽ:
1. Tự tìm file server chính (main.py / server.py / app.py)
2. Phát hiện pattern FastMCP đang dùng
3. Thêm import + đăng ký tool
4. Tạo backup file gốc (.bak)
"""

from __future__ import annotations

import re
import shutil
import sys
from pathlib import Path


IMPORT_LINE   = "from tool_ask_documents import ask_documents, TOOL_NAME, TOOL_DESCRIPTION"
REGISTER_LINE = "mcp.add_tool(ask_documents, name=TOOL_NAME, description=TOOL_DESCRIPTION)"

CANDIDATES = ["main.py", "server.py", "app.py"]


def find_server_file(base: Path) -> Path | None:
    for name in CANDIDATES:
        f = base / name
        if f.exists():
            return f
    return None


def already_patched(content: str) -> bool:
    return "ask_documents" in content


def detect_mcp_var(content: str) -> str:
    """Tìm tên biến FastMCP instance (mcp / server / app)."""
    m = re.search(r"^(\w+)\s*=\s*FastMCP\(", content, re.MULTILINE)
    return m.group(1) if m else "mcp"


def patch_add_tool_style(content: str, mcp_var: str) -> str:
    """Thêm mcp.add_tool(...) sau dòng khai báo FastMCP instance."""
    register = f'{mcp_var}.add_tool(ask_documents, name=TOOL_NAME, description=TOOL_DESCRIPTION)'
    # Chèn sau dòng = FastMCP(...)
    pattern = r'(^' + re.escape(mcp_var) + r'\s*=\s*FastMCP\([^\)]*\))'
    replacement = r'\1\n' + register
    new = re.sub(pattern, replacement, content, flags=re.MULTILINE)
    return new


def patch_imports(content: str) -> str:
    """Thêm import sau block import cuối cùng."""
    # Tìm dòng import cuối
    lines = content.splitlines(keepends=True)
    last_import_idx = 0
    for i, line in enumerate(lines):
        if re.match(r'^(import |from )', line):
            last_import_idx = i

    lines.insert(last_import_idx + 1, IMPORT_LINE + "\n")
    return "".join(lines)


def main():
    base = Path(__file__).parent
    server_file = find_server_file(base)

    if server_file is None:
        print(f"❌ Không tìm thấy file server trong {base}")
        print(f"   Thử các tên: {CANDIDATES}")
        print("   Hãy thêm thủ công theo hướng dẫn trong tool_ask_documents.py")
        sys.exit(1)

    content = server_file.read_text(encoding="utf-8")

    if already_patched(content):
        print(f"✅ {server_file.name} đã có ask_documents — bỏ qua.")
        sys.exit(0)

    # Backup
    backup = server_file.with_suffix(".py.bak")
    shutil.copy2(server_file, backup)
    print(f"📦 Backup: {backup}")

    mcp_var = detect_mcp_var(content)
    print(f"🔍 Phát hiện FastMCP instance: '{mcp_var}'")

    # Patch import
    content = patch_imports(content)

    # Patch register
    if f"{mcp_var} = FastMCP" in content:
        content = patch_add_tool_style(content, mcp_var)
        print(f"✏️  Thêm {mcp_var}.add_tool(ask_documents, ...)")
    else:
        # Fallback: thêm vào cuối file
        content += f"\n\n# ask_documents tool (RAG)\n{REGISTER_LINE}\n"
        print(f"✏️  Thêm vào cuối file: {REGISTER_LINE}")

    server_file.write_text(content, encoding="utf-8")
    print(f"✅ Đã patch {server_file.name} thành công!")
    print()
    print("Bước tiếp theo:")
    print("  1. Đảm bảo RAG_SERVICE_URL trong docker-compose trỏ đúng")
    print("  2. docker compose restart dms-mcp")
    print("  3. Test: hỏi chatbot 'tìm tài liệu ông Hưng ký'")


if __name__ == "__main__":
    main()
