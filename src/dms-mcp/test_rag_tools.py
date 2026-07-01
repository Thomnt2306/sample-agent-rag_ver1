#!/usr/bin/env python3
"""
test_rag_tools.py — Script kiểm thử RAG tools qua MCP endpoint.

Chạy: python test_rag_tools.py
Yêu cầu: dms-mcp và rag-service đang chạy.
"""

import asyncio
import json
import httpx

MCP_URL  = "http://localhost:8011/mcp"
RAG_URL  = "http://localhost:8100"

GREEN  = "\033[92m"
RED    = "\033[91m"
YELLOW = "\033[93m"
BOLD   = "\033[1m"
RESET  = "\033[0m"


def ok(msg):   print(f"  {GREEN}✓{RESET} {msg}")
def fail(msg): print(f"  {RED}✗{RESET} {msg}")
def info(msg): print(f"  {YELLOW}→{RESET} {msg}")
def header(msg): print(f"\n{BOLD}{msg}{RESET}")


async def mcp_tools_list(client) -> list[str]:
    """Lấy danh sách tools từ MCP server."""
    resp = await client.post(MCP_URL, json={
        "jsonrpc": "2.0", "method": "tools/list", "id": 1
    })
    resp.raise_for_status()
    data = resp.json()
    tools = data.get("result", {}).get("tools", [])
    return [t["name"] for t in tools]


async def mcp_call_tool(client, name: str, arguments: dict) -> str:
    """Gọi một tool qua MCP và trả về nội dung text."""
    resp = await client.post(MCP_URL, json={
        "jsonrpc": "2.0",
        "method": "tools/call",
        "id": 2,
        "params": {"name": name, "arguments": arguments},
    })
    resp.raise_for_status()
    data = resp.json()
    result = data.get("result", {})
    content = result.get("content", [])
    return content[0]["text"] if content else str(result)


async def run_tests():
    print(f"\n{BOLD}{'='*55}{RESET}")
    print(f"{BOLD}  RAG Tools Integration Test{RESET}")
    print(f"{BOLD}{'='*55}{RESET}")

    async with httpx.AsyncClient(timeout=60) as client:

        # ── Test 1: RAG Service health ────────────────────────────
        header("1. Kiểm tra RAG Service")
        try:
            r = await client.get(f"{RAG_URL}/health")
            data = r.json()
            status = data.get("status")
            chunks = data.get("vector_store", {}).get("total_chunks", 0)
            if status == "ok":
                ok(f"RAG Service đang chạy — {chunks} chunks đã index")
            else:
                fail(f"RAG Service status: {status}")
        except Exception as e:
            fail(f"RAG Service không phản hồi: {e}")
            print(f"\n  {RED}Dừng test — RAG Service chưa chạy.{RESET}")
            print(f"  Chạy: docker compose up -d rag-service chromadb\n")
            return

        # ── Test 2: MCP tools/list ────────────────────────────────
        header("2. Kiểm tra MCP tools/list")
        try:
            tools = await mcp_tools_list(client)
            info(f"Tools hiện có: {', '.join(tools)}")

            required = {"ask_documents", "search_documents_rag", "get_rag_status"}
            missing  = required - set(tools)
            if not missing:
                ok("Tất cả RAG tools đã đăng ký vào MCP")
            else:
                fail(f"Thiếu tools: {missing}")
                print(f"\n  {YELLOW}Hãy chắc chắn đã thêm register_rag_tools(mcp) vào server.py{RESET}\n")
                return
        except Exception as e:
            fail(f"Không gọi được MCP: {e}")
            return

        # ── Test 3: get_rag_status ────────────────────────────────
        header("3. Tool: get_rag_status")
        try:
            result = await mcp_call_tool(client, "get_rag_status", {})
            ok("Tool trả về response")
            info(result.replace("\n", "\n     "))
        except Exception as e:
            fail(f"Lỗi: {e}")

        # ── Test 4: ask_documents (không có data) ─────────────────
        header("4. Tool: ask_documents (khi chưa có tài liệu)")
        try:
            result = await mcp_call_tool(client, "ask_documents", {
                "question": "Công ty ABC có mã số thuế là gì?",
                "top_k": 3,
            })
            ok("Tool phản hồi đúng (không crash khi vector store trống)")
            info(result[:200].replace("\n", "\n     "))
        except Exception as e:
            fail(f"Lỗi: {e}")

        # ── Test 5: search_documents_rag ──────────────────────────
        header("5. Tool: search_documents_rag")
        try:
            result = await mcp_call_tool(client, "search_documents_rag", {
                "query": "hợp đồng kinh doanh",
                "top_k": 3,
            })
            ok("Tool phản hồi đúng")
            info(result[:200].replace("\n", "\n     "))
        except Exception as e:
            fail(f"Lỗi: {e}")

        # ── Test 6: Ingest test data + ask ────────────────────────
        header("6. Ingest dữ liệu test và hỏi đáp")
        test_text = (
            "CÔNG TY TNHH ABC VIỆT NAM\n"
            "Mã số thuế: 9999-XYZ-2025\n"
            "Địa chỉ: 123 Đường Lý Thường Kiệt, Quận 10, TP.HCM\n"
            "Người đại diện pháp luật: Nguyễn Văn A\n"
            "Ngành nghề kinh doanh chính: Phần mềm và dịch vụ CNTT\n"
            "Vốn điều lệ: 5.000.000.000 VNĐ (Năm tỷ đồng)\n"
            "Ngày thành lập: 01/01/2020"
        )
        try:
            r = await client.post(f"{RAG_URL}/ingest", json={
                "doc_id": "test-abc-001",
                "text": test_text,
                "metadata": {"file_name": "cong-ty-abc.txt", "doc_type": "company_info"},
            })
            r.raise_for_status()
            ingest_data = r.json()
            ok(f"Ingest thành công: {ingest_data.get('chunks_stored', 0)} chunks")

            # Hỏi về dữ liệu vừa ingest
            result = await mcp_call_tool(client, "ask_documents", {
                "question": "Mã số thuế của công ty ABC là gì?",
                "top_k": 3,
            })
            ok("ask_documents trả về kết quả sau khi ingest")
            info(result[:300].replace("\n", "\n     "))

            # Kiểm tra câu trả lời có chứa mã thuế giả
            if "9999-XYZ-2025" in result:
                ok("✅ RAG đọc đúng dữ liệu từ vector store (mã thuế 9999-XYZ-2025 xuất hiện)")
            else:
                fail("RAG không trả về mã thuế đúng — kiểm tra embedding và ChromaDB")

        except Exception as e:
            fail(f"Lỗi trong test ingest+query: {e}")

        # ── Cleanup test data ─────────────────────────────────────
        try:
            await client.delete(f"{RAG_URL}/documents/test-abc-001")
        except Exception:
            pass

    # ── Summary ───────────────────────────────────────────────────
    print(f"\n{BOLD}{'='*55}{RESET}")
    print(f"{BOLD}  Kết quả: Xem các ✓ / ✗ ở trên{RESET}")
    print(f"\n  Nếu Test 6 pass → RAG đang hoạt động đúng!")
    print(f"  Chatbot giờ có thể dùng ask_documents để hỏi đáp thông minh.")
    print(f"{BOLD}{'='*55}{RESET}\n")


if __name__ == "__main__":
    asyncio.run(run_tests())
