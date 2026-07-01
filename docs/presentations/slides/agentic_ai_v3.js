/**
 * Agentic AI & AI Agent — Survey Presentation
 * Brand: Cyber Eye (cybereye.vn)
 * Version 3 — May 2026
 */
const pptxgen = require("pptxgenjs");
const fs = require("fs");

// ─── CYBER EYE BRAND PALETTE ───────────────────────────────────────────────
// Restrained, professional: navy + teal/cyan accent, white backgrounds
const C = {
  // Core brand
  NAVY:        "0A1628",   // Deep navy (logo dark)
  NAVY_MID:    "0F2B46",   // Mid navy for headers
  TEAL:        "0095B8",   // Logo cyan-teal
  TEAL_LIGHT:  "E6F6FA",   // Very light teal for card backgrounds
  TEAL_MID:    "B3E4EF",   // Mid teal for accents
  DARK_TEAL:   "006F8C",   // Darker teal for variety

  // Neutrals (used for most backgrounds — reduces visual noise)
  WHITE:       "FFFFFF",
  OFF_WHITE:   "F8FAFC",
  LIGHT_GRAY:  "F1F5F9",
  BORDER:      "E2E8F0",
  BORDER_MID:  "CBD5E1",

  // Text
  TEXT_DARK:   "0F172A",
  TEXT_MID:    "334155",
  TEXT_MUTED:  "64748B",

  // Accents (used sparingly — 1-2 per slide max)
  ACCENT_1:    "1E7F9C",   // Slightly lighter teal (secondary accent)
  ACCENT_2:    "2D5F75",   // Steel blue (tertiary)

  // Status (for tables/badges only)
  GREEN:       "16A34A",
  AMBER:       "D97706",
  RED_SOFT:    "DC2626",
};

// Logo path
const LOGO_PATH = "logo-ce.png";

// ─── HELPERS ───────────────────────────────────────────────────────────────

function addLogo(sl, x = 8.8, y = 0.12, w = 0.95, h = 0.93) {
  if (fs.existsSync(LOGO_PATH)) {
    sl.addImage({ path: LOGO_PATH, x, y, w, h });
  }
}

function addSlideHeader(sl, title, subtitle = null) {
  // Thin top bar
  sl.addShape("rect", { x: 0, y: 0, w: 10, h: 0.08, fill: { color: C.TEAL }, line: { color: C.TEAL } });
  sl.addText(title, { x: 0.4, y: 0.2, w: 8.2, h: 0.6, fontSize: 24, bold: true, color: C.NAVY });
  if (subtitle) {
    sl.addText(subtitle, { x: 0.4, y: 0.8, w: 8.2, h: 0.28, fontSize: 11.5, color: C.TEXT_MUTED, italic: true });
  }
  // Divider line
  sl.addShape("rect", { x: 0.4, y: 1.1, w: 9.2, h: 0.025, fill: { color: C.BORDER }, line: { color: C.BORDER } });
  addLogo(sl);
}

function addSectionSlide(sl, num, title, subtitle) {
  sl.background = { color: C.NAVY };
  // Left accent bar
  sl.addShape("rect", { x: 0, y: 0, w: 0.2, h: 5.625, fill: { color: C.TEAL }, line: { color: C.TEAL } });
  // Big number watermark
  sl.addText(`0${num}`, { x: 0.3, y: 1.2, w: 3, h: 2, fontSize: 96, bold: true, color: C.TEAL, transparency: 75 });
  sl.addText(title, { x: 0.4, y: 2.6, w: 8.8, h: 0.8, fontSize: 32, bold: true, color: C.WHITE });
  if (subtitle) sl.addText(subtitle, { x: 0.4, y: 3.45, w: 8.5, h: 0.55, fontSize: 14, color: C.TEAL_MID, italic: true });
  addLogo(sl, 8.6, 0.15, 1.1, 1.08);
}

function card(sl, x, y, w, h, bg = C.WHITE, borderColor = C.BORDER) {
  sl.addShape("rect", { x, y, w, h, fill: { color: bg }, line: { color: borderColor, width: 0.75 } });
}

function accentBar(sl, x, y, h, color = C.TEAL) {
  sl.addShape("rect", { x, y, w: 0.1, h, fill: { color }, line: { color } });
}

function bullet(sl, icon, x, y, text, textX, w, color = C.TEAL, fontSize = 10) {
  sl.addShape("ellipse", { x, y, w: 0.14, h: 0.14, fill: { color }, line: { color } });
  sl.addText(text, { x: textX, y: y - 0.03, w, h: 0.26, fontSize, color: C.TEXT_MID });
}

// ─── BUILD ─────────────────────────────────────────────────────────────────
async function build() {
  const pres = new pptxgen();
  pres.layout = "LAYOUT_16x9";
  pres.title  = "Agentic AI & AI Agent — Survey Toàn Diện";
  pres.author = "Cyber Eye Research Team";

  // ════════════════════════════════════════
  // S1 — COVER
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.NAVY };
    // Geometric accent — single circle, subtle
    sl.addShape("ellipse", { x: 7.2, y: -1.0, w: 5.5, h: 5.5, fill: { color: C.TEAL, transparency: 92 }, line: { color: C.TEAL, transparency: 90 } });
    sl.addShape("ellipse", { x: 8.2, y: 0.5,  w: 2.5, h: 2.5, fill: { color: C.TEAL, transparency: 86 }, line: { color: C.TEAL, transparency: 84 } });

    // Left accent bar
    sl.addShape("rect", { x: 0, y: 0, w: 0.2, h: 5.625, fill: { color: C.TEAL }, line: { color: C.TEAL } });

    // Tag
    sl.addShape("rect", { x: 0.42, y: 0.75, w: 2.5, h: 0.36, fill: { color: C.TEAL, transparency: 8 }, line: { color: C.TEAL } });
    sl.addText("SURVEY & RESEARCH", { x: 0.42, y: 0.75, w: 2.5, h: 0.36, fontSize: 9.5, bold: true, color: C.WHITE, align: "center", valign: "middle" });

    sl.addText("Agentic AI", { x: 0.42, y: 1.28, w: 8.5, h: 1.0, fontSize: 52, bold: true, color: C.WHITE });
    sl.addText("& AI Agent", { x: 0.42, y: 2.2,  w: 8.5, h: 0.9, fontSize: 52, bold: true, color: C.TEAL });
    sl.addText("Survey Tổng Quan — Kiến Trúc, Cơ Chế, Framework & Định Hướng Ứng Dụng", {
      x: 0.42, y: 3.2, w: 8.5, h: 0.45, fontSize: 14, color: "A8C8D8", italic: true
    });

    // Bottom bar
    sl.addShape("rect", { x: 0, y: 5.08, w: 10, h: 0.545, fill: { color: C.NAVY_MID }, line: { color: C.NAVY_MID } });
    if (fs.existsSync(LOGO_PATH)) {
      sl.addImage({ path: LOGO_PATH, x: 0.35, y: 5.1, w: 0.52, h: 0.51 });
    }
    sl.addText("Cyber Eye — Beyond Your Eyes  |  cybereye.vn", { x: 0.95, y: 5.08, w: 4.5, h: 0.545, fontSize: 11.5, color: "A8C8D8", valign: "middle" });
    sl.addText("Tháng 5, 2026  |  Tài liệu nội bộ", { x: 6, y: 5.08, w: 3.8, h: 0.545, fontSize: 11, color: "A8C8D8", align: "right", valign: "middle" });
  }

  // ════════════════════════════════════════
  // S2 — AGENDA
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Nội dung trình bày", "Cấu trúc 9 phần — từ lý thuyết đến ứng dụng thực tế tại Cyber Eye");

    const sections = [
      { num:"01", title:"Agentic AI là gì?",          sub:"Định nghĩa, phân loại, so sánh",              color: C.TEAL },
      { num:"02", title:"Tại sao cần AI Agent?",       sub:"Drivers, hạn chế & giá trị mang lại",        color: C.ACCENT_1 },
      { num:"03", title:"Các thành phần (Components)", sub:"7 components theo chuẩn IBM",                color: C.TEAL },
      { num:"04", title:"Kiến trúc (Architecture)",    sub:"Reactive · Deliberative · Cognitive · MAS",  color: C.ACCENT_1 },
      { num:"05", title:"Cơ chế hoạt động",            sub:"ReAct loop · Tool Calling · Protocols",      color: C.TEAL },
      { num:"06", title:"Frameworks phát triển",       sub:"LangGraph · ADK · CrewAI · AutoGen...",      color: C.ACCENT_1 },
      { num:"07", title:"OSS Applications",            sub:"AutoGPT · MetaGPT · OpenHands...",           color: C.TEAL },
      { num:"08", title:"Ứng dụng tại Cyber Eye",      sub:"OCR · DMS · ERP · AXA Workflow",            color: C.ACCENT_1 },
      { num:"09", title:"Thách thức & Kết luận",       sub:"Rủi ro · Lộ trình · Tài liệu tham khảo",   color: C.TEAL },
    ];

    const cols = [0.4, 5.05];
    sections.forEach((s, i) => {
      const x = cols[i % 2];
      const y = 1.28 + Math.floor(i / 2) * 0.98;
      card(sl, x, y, 4.4, 0.82, C.OFF_WHITE, C.BORDER);
      accentBar(sl, x, y, 0.82, s.color);
      sl.addText(s.num, { x: x + 0.18, y: y + 0.05, w: 0.5, h: 0.36, fontSize: 16, bold: true, color: s.color });
      sl.addText(s.title, { x: x + 0.7, y: y + 0.06, w: 3.6, h: 0.36, fontSize: 13, bold: true, color: C.TEXT_DARK });
      sl.addText(s.sub,   { x: x + 0.7, y: y + 0.44, w: 3.6, h: 0.28, fontSize: 9.5, color: C.TEXT_MUTED });
    });
    // Last item (9th) centered in its row
    const s9 = sections[8];
    const x9 = 0.4, y9 = 1.28 + 4 * 0.98;
    card(sl, x9, y9, 9.2, 0.82, C.OFF_WHITE, C.BORDER);
    accentBar(sl, x9, y9, 0.82, s9.color);
    sl.addText(s9.num,   { x: x9 + 0.18, y: y9 + 0.05, w: 0.5,  h: 0.36, fontSize: 16, bold: true, color: s9.color });
    sl.addText(s9.title, { x: x9 + 0.7,  y: y9 + 0.06, w: 4,    h: 0.36, fontSize: 13, bold: true, color: C.TEXT_DARK });
    sl.addText(s9.sub,   { x: x9 + 0.7,  y: y9 + 0.44, w: 8.2,  h: 0.28, fontSize: 9.5, color: C.TEXT_MUTED });
  }

  // ════════════════════════════════════════
  // S3 — SECTION 01 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 1, "Agentic AI là gì?", "Định nghĩa · Phân loại · So sánh với Traditional AI & LLM"); }

  // ════════════════════════════════════════
  // S4 — ĐỊNH NGHĨA
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "AI Agent — Định nghĩa & Đặc điểm cốt lõi");

    // Definition box
    card(sl, 0.4, 1.22, 9.2, 0.82, C.TEAL_LIGHT, C.TEAL);
    accentBar(sl, 0.4, 1.22, 0.82, C.TEAL);
    sl.addText([
      { text: "AI Agent ", options: { bold: true, color: C.NAVY } },
      { text: "là hệ thống AI có khả năng ", options: { color: C.TEXT_DARK } },
      { text: "tự chủ nhận thức môi trường, lập kế hoạch và thực thi hành động", options: { bold: true, color: C.TEAL } },
      { text: " để đạt được mục tiêu, sử dụng công cụ và tương tác với thế giới bên ngoài.", options: { color: C.TEXT_DARK } },
    ], { x: 0.62, y: 1.26, w: 8.85, h: 0.74, fontSize: 13.5, valign: "middle" });

    const props = [
      { icon: "🎯", title: "Autonomous",           desc: "Tự quyết định hành động\nkhông cần human\nhướng dẫn từng bước" },
      { icon: "🔄", title: "Goal-Oriented",         desc: "Có mục tiêu rõ ràng,\nlập kế hoạch & điều chỉnh\nliên tục theo context" },
      { icon: "🛠️", title: "Tool-Using",            desc: "Gọi APIs, chạy code,\ntìm kiếm web, đọc/ghi\ndatabase tự động" },
      { icon: "🧠", title: "Multi-step Reasoning",  desc: "Suy luận nhiều bước,\nbẻ nhỏ bài toán phức tạp\nthành sub-tasks" },
    ];
    props.forEach((p, i) => {
      const x = 0.4 + i * 2.32;
      card(sl, x, 2.2, 2.18, 3.0, C.OFF_WHITE, C.BORDER);
      sl.addShape("ellipse", { x: x + 0.69, y: 2.35, w: 0.8, h: 0.8, fill: { color: C.TEAL_LIGHT }, line: { color: C.TEAL } });
      sl.addText(p.icon,   { x: x + 0.69, y: 2.35, w: 0.8, h: 0.8, fontSize: 22, align: "center", valign: "middle" });
      sl.addText(p.title,  { x: x + 0.08, y: 3.25, w: 2.02, h: 0.38, fontSize: 12.5, bold: true, color: C.NAVY, align: "center" });
      sl.addText(p.desc,   { x: x + 0.08, y: 3.62, w: 2.02, h: 1.38, fontSize: 10, color: C.TEXT_MID, align: "center" });
    });

    sl.addText("Sự tiến hóa: Rule-based → ML Models → LLMs → ", { x: 0.4, y: 5.3, w: 7, h: 0.26, fontSize: 10.5, color: C.TEXT_MUTED });
    sl.addText("Agentic AI (2023–nay)", { x: 6.95, y: 5.3, w: 2.5, h: 0.26, fontSize: 10.5, bold: true, color: C.TEAL });
  }

  // ════════════════════════════════════════
  // S5 — COMPARISON TABLE
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "So sánh: Traditional Software · LLM · AI Agent");

    const headers = ["Tiêu chí", "Traditional Software / RPA", "LLM đơn thuần", "AI Agent 🏆"];
    const rows = [
      ["Tư duy & Lập kế hoạch",  "❌ Không có", "⚠️ Giới hạn 1 lượt",      "✅ Multi-step, phân rã"],
      ["Tự chủ hành động",       "❌ Script cứng", "❌ Chỉ trả lời text",    "✅ Tự quyết định & thực thi"],
      ["Sử dụng công cụ",        "✅ Lập trình sẵn", "⚠️ Function calling",  "✅ Gọi APIs, DB, code"],
      ["Xử lý bất ngờ",          "❌ Fail ngoài script", "⚠️ Suy luận, không hành động", "✅ Adapt & recover"],
      ["Memory & Context",       "❌ State machine đơn giản", "⚠️ Context window ngắn", "✅ Short + Long-term"],
      ["Multi-agent phối hợp",   "❌ Không hỗ trợ", "❌ Không có",           "✅ Orchestrate nhiều agent"],
    ];

    const colW = [2.25, 2.35, 2.65, 2.55];
    const tableData = [];
    tableData.push(headers.map((h, i) => ({
      text: h,
      options: { fill: { color: i === 3 ? C.TEAL : C.NAVY }, color: C.WHITE, bold: true, fontSize: 11, align: "center" }
    })));
    rows.forEach((row, ri) => {
      tableData.push(row.map((cell, ci) => ({
        text: cell,
        options: {
          fill: { color: ci === 3 ? C.TEAL_LIGHT : (ri % 2 === 0 ? C.WHITE : C.OFF_WHITE) },
          color: C.TEXT_DARK, fontSize: 10.5, align: ci === 0 ? "left" : "center"
        }
      })));
    });
    sl.addTable(tableData, { x: 0.4, y: 1.25, w: 9.8, colW, border: { pt: 0.5, color: C.BORDER } });

    card(sl, 0.4, 5.08, 9.2, 0.42, C.NAVY, C.NAVY);
    sl.addText("💡  AI Agent = LLM + Tools + Memory + Planning + Autonomy", {
      x: 0.4, y: 5.08, w: 9.2, h: 0.42, fontSize: 12.5, bold: true, color: C.WHITE, align: "center", valign: "middle"
    });
  }

  // ════════════════════════════════════════
  // S6 — SECTION 02 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 2, "Tại sao cần AI Agent?", "Hạn chế của automation cũ · Business drivers · Market outlook 2026"); }

  // ════════════════════════════════════════
  // S7 — WHY
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Giá trị kinh doanh & Xu hướng thị trường 2026");

    const stats = [
      { val: "$47B",  label: "Agentic AI market\n2030 (dự báo)",             color: C.TEAL },
      { val: "45%",   label: "CAGR tăng trưởng\n2024–2030",                  color: C.ACCENT_1 },
      { val: "70%",   label: "Doanh nghiệp F500 triển khai\nAI Agent (2025)",color: C.TEAL },
      { val: "10×",   label: "Tăng năng suất tác vụ\nlặp lại (McKinsey)",    color: C.ACCENT_1 },
    ];
    stats.forEach((s, i) => {
      const x = 0.4 + i * 2.32;
      card(sl, x, 1.22, 2.18, 1.55, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y: 1.22, w: 2.18, h: 0.06, fill: { color: s.color }, line: { color: s.color } });
      sl.addText(s.val,   { x, y: 1.32, w: 2.18, h: 0.72, fontSize: 36, bold: true, color: s.color, align: "center" });
      sl.addText(s.label, { x, y: 2.02, w: 2.18, h: 0.68, fontSize: 9, color: C.TEXT_MID, align: "center" });
    });

    const limits = [
      { cat: "RPA / Rule-based", icon: "🤖", items: ["Brittle khi UI thay đổi dù nhỏ", "Không xử lý exception", "Tốn kém bảo trì", "Không hiểu ngữ nghĩa"] },
      { cat: "LLM Đơn thuần",    icon: "💬", items: ["Không thực hiện hành động thực", "Không có bộ nhớ liên phiên", "Hallucination chuỗi dài", "Không tích hợp hệ thống"] },
      { cat: "Manual Process",   icon: "👤", items: ["Không scalable", "Lỗi do mệt mỏi", "Chi phí nhân sự cao", "Không hoạt động 24/7"] },
    ];
    limits.forEach((l, i) => {
      const x = 0.4 + i * 3.08;
      card(sl, x, 2.92, 2.92, 2.3, C.OFF_WHITE, C.BORDER);
      sl.addShape("rect", { x, y: 2.92, w: 2.92, h: 0.44, fill: { color: C.NAVY }, line: { color: C.NAVY } });
      sl.addText(l.icon + "  " + l.cat, { x: x + 0.1, y: 2.92, w: 2.72, h: 0.44, fontSize: 12, bold: true, color: C.WHITE, valign: "middle" });
      l.items.forEach((item, j) => {
        sl.addShape("ellipse", { x: x + 0.16, y: 3.51 + j * 0.42, w: 0.12, h: 0.12, fill: { color: C.TEAL }, line: { color: C.TEAL } });
        sl.addText(item, { x: x + 0.36, y: 3.47 + j * 0.42, w: 2.44, h: 0.36, fontSize: 10, color: C.TEXT_MID });
      });
    });

    card(sl, 0.4, 5.28, 9.2, 0.3, C.TEAL_LIGHT, C.TEAL);
    sl.addText("→  AI Agent giải quyết cả 3 hạn chế: tự chủ + context-aware + tích hợp hệ thống seamlessly", {
      x: 0.5, y: 5.28, w: 9.0, h: 0.3, fontSize: 10.5, color: C.DARK_TEAL, valign: "middle", italic: true
    });
  }

  // ════════════════════════════════════════
  // S8 — SECTION 03 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 3, "Các thành phần của AI Agent", "7 Components theo chuẩn IBM Think · ibm.com/think/topics/components-of-ai-agents"); }

  // ════════════════════════════════════════
  // S9 — IBM COMPONENTS (1/2)
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "7 Thành phần cốt lõi của AI Agent (IBM, 2025)", "Nguồn: ibm.com/think/topics/components-of-ai-agents");

    // Source banner
    card(sl, 0.4, 1.22, 9.2, 0.38, C.TEAL_LIGHT, C.TEAL);
    sl.addText("Theo IBM: \"AI agents rely on a set of interconnected components that enable them to perceive their environment, process information, decide, collaborate, take meaningful actions and learn.\"", {
      x: 0.55, y: 1.22, w: 9.0, h: 0.38, fontSize: 9.5, color: C.DARK_TEAL, valign: "middle", italic: true
    });

    const comps = [
      { n:"1", name:"Perception",       icon:"👁️", desc:"Nhận diện và xử lý đầu vào từ môi trường: văn bản, hình ảnh, âm thanh, dữ liệu có cấu trúc. Sử dụng NLP, OCR, object detection, sentiment analysis. Độ chính xác của module này ảnh hưởng trực tiếp đến mọi quyết định tiếp theo.", color: C.TEAL },
      { n:"2", name:"Memory",           icon:"💾", desc:"Lưu trữ và truy hồi thông tin theo 2 tầng: (a) Short-term memory — context window hiện tại; (b) Long-term memory — vector DB, structured DB lưu qua nhiều phiên. Cho phép agent học từ lịch sử và duy trì ngữ cảnh.", color: C.ACCENT_1 },
      { n:"3", name:"Reasoning",        icon:"🧠", desc:"LLM đóng vai trò brain — phân tích tình huống, đánh giá lựa chọn, đưa ra quyết định. Bao gồm Chain-of-Thought (CoT), self-reflection, và constraint-aware reasoning. Là module trung tâm, điều phối tất cả các module khác.", color: C.TEAL },
      { n:"4", name:"Planning",         icon:"📋", desc:"Lập kế hoạch step-by-step trước khi thực thi, khác với reactive agents phản ứng tức thì. Bao gồm: task decomposition, sub-goal generation, dependency management. Frameworks: ReAct, ReWOO, Chain-of-Thought, ToT, MCTS.", color: C.ACCENT_1 },
    ];

    comps.forEach((c, i) => {
      const col = i % 2; const row = Math.floor(i / 2);
      const x = 0.4 + col * 4.72; const y = 1.72 + row * 1.82;
      card(sl, x, y, 4.52, 1.68, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y, w: 4.52, h: 0.48, fill: { color: c.color }, line: { color: c.color } });
      sl.addText(c.n,     { x: x + 0.1,  y, w: 0.32, h: 0.48, fontSize: 11, bold: true, color: C.WHITE, valign: "middle" });
      sl.addText(c.icon + "  " + c.name, { x: x + 0.42, y, w: 3.98, h: 0.48, fontSize: 13.5, bold: true, color: C.WHITE, valign: "middle" });
      sl.addText(c.desc,  { x: x + 0.12, y: y + 0.54, w: 4.28, h: 1.06, fontSize: 9.5, color: C.TEXT_MID });
    });
  }

  // ════════════════════════════════════════
  // S10 — IBM COMPONENTS (2/2)
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "7 Thành phần cốt lõi (tiếp theo)", "Components 5–7: Action/Tool Calling · Learning · Communication");

    const comps2 = [
      { n:"5", name:"Action / Tool Calling", icon:"⚙️",
        desc:"Thực thi hành động sau khi reasoning & planning. Bao gồm tool calling (gọi APIs, chạy code, truy vấn DB) và direct environment interaction (điều khiển robot, ghi file). IBM: \"Tool calling is the mechanism used in agentic AI systems where an agent invokes external tools, APIs or functions.\"",
        extra: "Tools: Web Search · Code REPL · DB Query · REST API · File I/O · IoT Control", color: C.TEAL },
      { n:"6", name:"Learning",              icon:"📚",
        desc:"Cải thiện hiệu suất dựa trên phản hồi và kinh nghiệm tích lũy. Bao gồm: supervised learning (từ labeled examples), reinforcement learning (từ reward signals), self-reflection (đánh giá kết quả và điều chỉnh). IBM: \"AI agents can store data about solutions to previous obstacles in a knowledge base.\"",
        extra: "Patterns: Feedback loops · RLHF · Self-critique · Iterative refinement", color: C.ACCENT_1 },
      { n:"7", name:"Communication",         icon:"🔗",
        desc:"Kết nối agent với con người, agents khác và hệ thống bên ngoài. Bao gồm: natural language I/O (human-agent), agent-to-agent messaging (qua A2A/MCP), API integration. Đây là module hỗ trợ multi-agent orchestration và human-in-the-loop workflows.",
        extra: "Protocols: MCP (Agent↔Tool) · A2A (Agent↔Agent) · REST/gRPC APIs", color: C.TEAL },
    ];

    comps2.forEach((c, i) => {
      const y = 1.25 + i * 1.42;
      card(sl, 0.4, y, 9.2, 1.28, C.WHITE, C.BORDER);
      sl.addShape("rect", { x: 0.4, y, w: 9.2, h: 0.46, fill: { color: c.color }, line: { color: c.color } });
      sl.addText(c.n + ".", { x: 0.52, y, w: 0.35, h: 0.46, fontSize: 11, bold: true, color: C.WHITE, valign: "middle" });
      sl.addText(c.icon + "  " + c.name, { x: 0.88, y, w: 8.5, h: 0.46, fontSize: 14, bold: true, color: C.WHITE, valign: "middle" });
      sl.addText(c.desc,  { x: 0.55, y: y + 0.52, w: 8.8, h: 0.55, fontSize: 9.5, color: C.TEXT_MID });
      sl.addText(c.extra, { x: 0.55, y: y + 1.04, w: 8.8, h: 0.2, fontSize: 9, color: c.color, bold: true, italic: true });
    });

    card(sl, 0.4, 5.48, 9.2, 0.14, C.TEAL_LIGHT, C.TEAL);
    sl.addText("Nguồn: IBM Think — ibm.com/think/topics/components-of-ai-agents (truy cập 2026)", {
      x: 0.5, y: 5.48, w: 9.0, h: 0.14, fontSize: 8.5, color: C.TEXT_MUTED, italic: true, valign: "middle"
    });
  }

  // ════════════════════════════════════════
  // S11 — SECTION 04 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 4, "Kiến trúc Agentic AI", "Reactive · Deliberative · Cognitive · Multi-Agent · Agentic RAG — theo IBM Think"); }

  // ════════════════════════════════════════
  // S12 — AGENTIC ARCHITECTURE TYPES
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Kiến trúc Agentic AI — 3 Paradigm chính", "Nguồn: ibm.com/think/topics/agentic-architecture (2025)");

    card(sl, 0.4, 1.22, 9.2, 0.38, C.TEAL_LIGHT, C.TEAL);
    sl.addText("IBM: \"Agentic AI architecture should be composed of components that address the core factors of agency: Intentionality (planning), forethought, self-reactiveness and self-reflectiveness.\"", {
      x: 0.55, y: 1.22, w: 9.0, h: 0.38, fontSize: 9.5, color: C.DARK_TEAL, valign: "middle", italic: true
    });

    const archs = [
      { title: "Reactive Architecture", icon: "⚡",
        desc: "Ánh xạ trực tiếp tình huống → hành động. Phản ứng dựa trên kích thích tức thì, không có bộ nhớ hay khả năng dự đoán. Nhanh nhưng không học được từ quá khứ.",
        pros: ["Rất nhanh, độ trễ thấp", "Đơn giản, dễ debug", "Phù hợp môi trường real-time"],
        cons: ["Không học từ quá khứ", "Không lập kế hoạch", "Giới hạn với task phức tạp"],
        ex: "Simple reflex chatbot, real-time IoT sensor", color: C.TEAL },
      { title: "Deliberative Architecture", icon: "🔄",
        desc: "Xây dựng internal model của thế giới. Phân tích môi trường, dự đoán kết quả và lập kế hoạch trước khi hành động. Phù hợp cho bài toán cần suy luận sâu.",
        pros: ["Lập kế hoạch dài hạn", "Xử lý bài toán phức tạp", "Thích nghi với thay đổi"],
        cons: ["Chậm hơn reactive", "Cần nhiều tài nguyên tính toán", "Uncertain environments khó"],
        ex: "Logistics optimizer, task planner agent", color: C.ACCENT_1 },
      { title: "Cognitive Agentic Architecture", icon: "🧩",
        desc: "Kiến trúc tiên tiến nhất — mô phỏng tư duy con người: perception, memory, reasoning, learning và adaptation hoạt động đồng thời theo từng module độc lập.",
        pros: ["Human-like reasoning", "Học từ kinh nghiệm", "Xử lý môi trường phức tạp"],
        cons: ["Phức tạp nhất để implement", "Chi phí tính toán cao", "Khó đảm bảo determinism"],
        ex: "LLM-based agents (ReAct, AutoGen, CrewAI)", color: C.TEAL },
    ];

    archs.forEach((a, i) => {
      const x = 0.4 + i * 3.1;
      card(sl, x, 1.72, 2.95, 3.48, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y: 1.72, w: 2.95, h: 0.5, fill: { color: a.color }, line: { color: a.color } });
      sl.addText(a.icon + "  " + a.title, { x: x + 0.1, y: 1.72, w: 2.75, h: 0.5, fontSize: 12, bold: true, color: C.WHITE, valign: "middle" });
      sl.addText(a.desc, { x: x + 0.1, y: 2.28, w: 2.75, h: 0.78, fontSize: 9, color: C.TEXT_MID });
      sl.addText("✅ Ưu điểm:", { x: x + 0.1, y: 3.1, w: 2.75, h: 0.24, fontSize: 9.5, bold: true, color: C.GREEN });
      a.pros.forEach((p, j) => sl.addText("· " + p, { x: x + 0.1, y: 3.34 + j * 0.24, w: 2.75, h: 0.22, fontSize: 8.5, color: C.TEXT_MID }));
      sl.addText("⚠️ Hạn chế:", { x: x + 0.1, y: 4.08, w: 2.75, h: 0.24, fontSize: 9.5, bold: true, color: C.AMBER });
      a.cons.forEach((c2, j) => sl.addText("· " + c2, { x: x + 0.1, y: 4.32 + j * 0.22, w: 2.75, h: 0.2, fontSize: 8.5, color: C.TEXT_MID }));
      sl.addText("VD: " + a.ex, { x: x + 0.1, y: 5.0, w: 2.75, h: 0.18, fontSize: 8, color: a.color, italic: true });
    });
  }

  // ════════════════════════════════════════
  // S13 — MULTI-AGENT ARCHITECTURE
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Multi-Agent System (MAS) Architecture", "Khi một agent không đủ — phân chia, hợp tác và orchestrate");

    const patterns = [
      { title: "Supervisor / Orchestrator",  icon: "👑", color: C.TEAL,
        desc: "1 Orchestrator điều phối nhiều Worker agents. Nhận task → phân công → tổng hợp kết quả. Phù hợp pipeline phức tạp.",
        when: "Phân tích văn bản, báo cáo tự động", w: 4.42, x: 0.4 },
      { title: "Peer-to-Peer / Collaborative", icon: "🤝", color: C.ACCENT_1,
        desc: "Agents ngang hàng giao tiếp trực tiếp. Phù hợp debating, review, cross-validation giữa specialist agents.",
        when: "Code review, document validation", w: 4.42, x: 5.18 },
      { title: "Sequential Pipeline",         icon: "➡️", color: C.TEAL,
        desc: "Output agent trước là input agent sau. Đơn giản, dễ debug, phù hợp ETL-style workflows.",
        when: "OCR → Extract → Validate → Store", w: 4.42, x: 0.4 },
      { title: "Hierarchical Multi-level",    icon: "🏛️", color: C.ACCENT_1,
        desc: "Manager → Sub-manager → Worker. Mỗi cấp xử lý độ phức tạp khác nhau của bài toán.",
        when: "Enterprise automation, multi-tier", w: 4.42, x: 5.18 },
    ];

    patterns.forEach((p, i) => {
      const y = 1.25 + Math.floor(i / 2) * 2.08;
      card(sl, p.x, y, p.w, 1.92, C.WHITE, C.BORDER);
      sl.addShape("rect", { x: p.x, y, w: p.w, h: 0.46, fill: { color: p.color }, line: { color: p.color } });
      sl.addText(p.icon + "  " + p.title, { x: p.x + 0.1, y, w: p.w - 0.2, h: 0.46, fontSize: 12.5, bold: true, color: C.WHITE, valign: "middle" });
      sl.addText(p.desc, { x: p.x + 0.1, y: y + 0.52, w: p.w - 0.2, h: 0.9, fontSize: 10, color: C.TEXT_MID });
      sl.addText("✅ " + p.when, { x: p.x + 0.1, y: y + 1.6, w: p.w - 0.2, h: 0.26, fontSize: 9.5, color: p.color, bold: true, italic: true });
    });
  }

  // ════════════════════════════════════════
  // S14 — SECTION 05 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 5, "Cơ chế hoạt động", "ReAct Loop · Tool Calling · MCP · A2A — Protocols & Standards 2025"); }

  // ════════════════════════════════════════
  // S15 — REACT LOOP
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "ReAct Pattern — Reasoning + Acting", "Vòng lặp cơ bản: Think → Act → Observe (Yao et al., 2022; IBM Think, 2025)");

    const steps = [
      { label:"THINK",   icon:"🧠", desc:"LLM phân tích context,\nxác định hành động\ntiếp theo phù hợp",          color: C.TEAL, x: 0.5 },
      { label:"ACT",     icon:"⚡", desc:"Thực thi: gọi tool,\nAPI call, viết code,\ntương tác hệ thống",          color: C.ACCENT_1, x: 3.62 },
      { label:"OBSERVE", icon:"👁️", desc:"Nhận kết quả từ tool,\ncập nhật context,\nquyết định bước tiếp",        color: C.TEAL, x: 6.74 },
    ];

    steps.forEach(s => {
      sl.addShape("ellipse", { x: s.x + 0.5, y: 1.9, w: 1.65, h: 1.65, fill: { color: s.color }, line: { color: s.color } });
      sl.addText(s.icon,  { x: s.x + 0.5, y: 1.95, w: 1.65, h: 0.82, fontSize: 30, align: "center", valign: "middle" });
      sl.addText(s.label, { x: s.x + 0.5, y: 2.8,  w: 1.65, h: 0.52, fontSize: 13, bold: true, color: C.WHITE, align: "center" });
      card(sl, s.x, 3.72, 2.65, 1.42, C.OFF_WHITE, C.BORDER);
      sl.addText(s.desc, { x: s.x + 0.1, y: 3.82, w: 2.45, h: 1.2, fontSize: 10.5, color: C.TEXT_MID, align: "center" });
    });

    // Arrows
    sl.addShape("line", { x: 2.15, y: 2.72, w: 1.47, h: 0, line: { color: C.TEXT_MUTED, width: 2 } });
    sl.addShape("line", { x: 5.27, y: 2.72, w: 1.47, h: 0, line: { color: C.TEXT_MUTED, width: 2 } });
    sl.addShape("line", { x: 1.32, y: 1.78, w: 6.95, h: 0, line: { color: C.TEAL, width: 1.5, dashType: "dash" } });
    sl.addText("↻  Vòng lặp liên tục cho đến khi đạt goal hoặc max iterations", {
      x: 2.5, y: 1.38, w: 5.5, h: 0.3, fontSize: 10, color: C.TEAL, align: "center", italic: true
    });

    card(sl, 0.4, 5.12, 9.2, 0.48, C.NAVY, C.NAVY);
    sl.addText([
      { text: "Trace:  ", options: { color: C.TEAL, bold: true } },
      { text: "Thought: cần tra đơn hàng #123  →  ", options: { color: "A0BCC8" } },
      { text: "Action: query_order(id=123)  →  ", options: { color: C.TEAL } },
      { text: "Obs: {status:'shipped'}  →  ", options: { color: "A0BCC8" } },
      { text: "Final Answer ✓", options: { color: C.WHITE, bold: true } },
    ], { x: 0.5, y: 5.12, w: 9.1, h: 0.48, fontSize: 9.5, valign: "middle" });
  }

  // ════════════════════════════════════════
  // S16 — TOOL CALLING
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Tool Calling — Cơ chế kết nối Agent với thế giới", "IBM: \"Tool calling is a key enabler of agentic AI\" — ibm.com/think/topics/tool-calling (2026)");

    card(sl, 0.4, 1.22, 9.2, 0.46, C.TEAL_LIGHT, C.TEAL);
    sl.addText("Tool calling / Function calling: LLM gọi các công cụ bên ngoài để thực hiện hành động vượt ra khỏi giới hạn của training data — real-time data, code execution, database queries, API calls.", {
      x: 0.56, y: 1.22, w: 9.0, h: 0.46, fontSize: 10.5, color: C.DARK_TEAL, valign: "middle"
    });

    const steps = [
      { n:"1", label:"User Input\n+ Tool Schema",    icon:"📋", color: C.TEAL },
      { n:"2", label:"LLM Quyết định\ngọi Tool nào", icon:"🧠", color: C.ACCENT_1 },
      { n:"3", label:"Trả về JSON\nTool Call",       icon:"📤", color: C.TEAL },
      { n:"4", label:"Executor chạy\nTool/API",      icon:"⚙️", color: C.ACCENT_1 },
      { n:"5", label:"Kết quả → LLM\n→ Final Ans",  icon:"✅", color: C.TEAL },
    ];
    steps.forEach((s, i) => {
      const x = 0.4 + i * 1.84;
      card(sl, x, 1.82, 1.72, 1.48, C.WHITE, s.color);
      sl.addShape("rect", { x, y: 1.82, w: 1.72, h: 0.06, fill: { color: s.color }, line: { color: s.color } });
      sl.addShape("ellipse", { x: x + 0.46, y: 1.95, w: 0.8, h: 0.8, fill: { color: s.color, transparency: 10 }, line: { color: s.color } });
      sl.addText(s.icon, { x: x + 0.46, y: 1.95, w: 0.8, h: 0.8, fontSize: 22, align: "center", valign: "middle" });
      sl.addText(s.n, { x: x + 0.06, y: 1.88, w: 0.28, h: 0.26, fontSize: 9.5, bold: true, color: s.color });
      sl.addText(s.label, { x: x + 0.06, y: 2.82, w: 1.6, h: 0.46, fontSize: 9.5, color: C.TEXT_DARK, align: "center" });
      if (i < 4) sl.addShape("line", { x: x + 1.72, y: 2.56, w: 0.12, h: 0, line: { color: C.TEXT_MUTED, width: 1.5 } });
    });

    const tools = [
      { cat: "🌐 Web & Search",    t: "Google Search, Bing, Tavily" },
      { cat: "💾 Database",        t: "SQL, NoSQL, Vector DB" },
      { cat: "💻 Code Execution",  t: "Python REPL, Bash, Jupyter" },
      { cat: "📂 File System",     t: "Read/Write files, OCR, PDF" },
      { cat: "🔗 External APIs",   t: "REST/GraphQL, Webhooks" },
      { cat: "📧 Communication",   t: "Email, Calendar, Slack, Teams" },
    ];
    sl.addText("Các loại Tool phổ biến:", { x: 0.4, y: 3.44, w: 9.2, h: 0.3, fontSize: 11.5, bold: true, color: C.TEXT_DARK });
    tools.forEach((t, i) => {
      const col = i % 3; const row = Math.floor(i / 3);
      const x = 0.4 + col * 3.08; const y = 3.8 + row * 0.56;
      sl.addShape("rect", { x, y: y + 0.06, w: 0.1, h: 0.34, fill: { color: C.TEAL }, line: { color: C.TEAL } });
      sl.addText(t.cat, { x: x + 0.2,  y, w: 1.35, h: 0.46, fontSize: 10, bold: true, color: C.TEXT_DARK, valign: "middle" });
      sl.addText(t.t,   { x: x + 1.58, y, w: 1.38, h: 0.46, fontSize: 9.5, color: C.TEXT_MUTED, valign: "middle" });
    });
  }

  // ════════════════════════════════════════
  // S17 — PROTOCOLS MCP / A2A
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Chuẩn giao thức: MCP · A2A", "Hệ sinh thái giao thức đang hội tụ về Open Standards — Linux Foundation (2025)");

    const protos = [
      { name:"MCP", full:"Model Context Protocol", by:"Anthropic, Nov 2024 → Linux Foundation Agentic AI Foundation", layer:"Agent ↔ Tool/Resource", icon:"🔌", color: C.TEAL, lc: C.TEAL_LIGHT,
        tagline: '"USB-C for AI Applications"',
        desc: "Chuẩn hóa cách LLM/Agent kết nối với tools, APIs và data sources. Định nghĩa schema của tools để agent biết cách gọi, input/output format và permissions.",
        features: ["JSON-RPC 2.0 over HTTP/SSE", "Tool discovery tự động qua schema", "Resource + Prompt templates", "Được OpenAI, Google, IBM hỗ trợ"],
        uc: "Agent gọi OCR tool, DB query, Web search" },
      { name:"A2A", full:"Agent-to-Agent Protocol", by:"Google Cloud Apr 2025; IBM ACP merged → Linux Foundation, Sep 2025", layer:"Agent ↔ Agent", icon:"🤝", color: C.ACCENT_1, lc: C.OFF_WHITE,
        tagline: '"Chuẩn giao tiếp liên agent"',
        desc: "Chuẩn hóa cách các agents khám phá và giao tiếp qua mạng. IBM's ACP (May 2025) đã merge vào A2A dưới Linux Foundation — tạo chuẩn duy nhất cho agent-to-agent.",
        features: ["HTTP endpoint chuẩn — Agent Card mô tả khả năng", "Task lifecycle management đầy đủ", "Authentication & permission scoping", "Cross-framework: LangGraph, ADK, CrewAI..."],
        uc: "OCR Agent → DMS Agent → ERP Agent" },
    ];

    protos.forEach((p, i) => {
      const x = 0.4 + i * 4.72;
      card(sl, x, 1.22, 4.52, 3.82, p.lc, p.color);
      sl.addShape("rect", { x, y: 1.22, w: 4.52, h: 0.62, fill: { color: p.color }, line: { color: p.color } });
      sl.addText(p.icon + "  " + p.name + " — " + p.full, { x: x + 0.12, y: 1.22, w: 4.28, h: 0.36, fontSize: 13, bold: true, color: C.WHITE, valign: "bottom" });
      sl.addText("by " + p.by + "  |  " + p.layer, { x: x + 0.12, y: 1.54, w: 4.28, h: 0.22, fontSize: 8, color: C.WHITE });
      sl.addText(p.tagline, { x: x + 0.12, y: 1.9, w: 4.28, h: 0.3, fontSize: 11.5, color: p.color, bold: true, italic: true });
      sl.addText(p.desc, { x: x + 0.12, y: 2.25, w: 4.28, h: 0.72, fontSize: 9.5, color: C.TEXT_MID });
      p.features.forEach((f, j) => {
        sl.addShape("ellipse", { x: x + 0.15, y: 3.06 + j * 0.3, w: 0.12, h: 0.12, fill: { color: p.color }, line: { color: p.color } });
        sl.addText(f, { x: x + 0.34, y: 3.02 + j * 0.3, w: 4.1, h: 0.28, fontSize: 9.5, color: C.TEXT_MID });
      });
      sl.addText("📍 " + p.uc, { x: x + 0.12, y: 4.7, w: 4.28, h: 0.28, fontSize: 9, color: p.color, italic: true });
    });

    card(sl, 0.4, 5.14, 9.2, 0.42, C.NAVY, C.NAVY);
    sl.addText("\"Build with ADK  ·  equip with MCP  ·  communicate with A2A\"  — A2A Protocol Docs, a2a-protocol.org", {
      x: 0.5, y: 5.14, w: 9.1, h: 0.42, fontSize: 11, color: C.WHITE, align: "center", valign: "middle", italic: true
    });
  }

  // ════════════════════════════════════════
  // S18 — SECTION 06 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 6, "Frameworks phát triển Agent", "LangGraph · Google ADK · CrewAI · AutoGen · LlamaIndex — So sánh toàn diện 2026"); }

  // ════════════════════════════════════════
  // S19 — FRAMEWORK COMPARISON TABLE
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "So sánh các AI Agent Frameworks", "Cập nhật tháng 5/2026 — nguồn: gurusup.com, zenml.io, atla-ai.com");

    const headers = ["Framework", "Ngôn ngữ", "Multi-Agent", "RAG/Memory", "Độ khó", "Production", "Best for"];
    const rows = [
      ["LangGraph",    "Python/JS", "✅ Graph-based",   "✅ Native LangChain", "⚠️ Cao",   "✅ Cao",  "Complex stateful workflows"],
      ["Google ADK",   "Python",    "✅ Hierarchical",  "⚠️ Cần tích hợp",    "⚠️ Trung", "✅ Cao",  "Cloud-native, A2A, Multimodal"],
      ["CrewAI",       "Python",    "✅ Role-based",    "⚠️ Cơ bản",           "✅ Thấp",  "✅ Tốt",  "Multi-role collaboration"],
      ["AutoGen",      "Python",    "✅ Conv-based",    "⚠️ Cần tích hợp",    "⚠️ Trung", "⚠️ Trung","Research & code agents"],
      ["LlamaIndex",   "Python",    "⚠️ Cơ bản",       "✅ Tốt nhất",         "⚠️ Trung", "✅ Cao",  "Document-heavy RAG apps"],
      ["Phidata/Agno", "Python",    "✅ Tốt",           "✅ Tích hợp sẵn",     "✅ Thấp",  "✅ Tốt",  "Fast prototyping & deploy"],
    ];

    const colW = [1.3, 1.0, 1.3, 1.55, 0.88, 0.88, 2.09];
    const tableData = [];
    tableData.push(headers.map(h => ({
      text: h, options: { fill: { color: C.NAVY }, color: C.WHITE, bold: true, fontSize: 10, align: "center" }
    })));
    rows.forEach((row, ri) => {
      tableData.push(row.map((cell, ci) => ({
        text: cell,
        options: {
          fill: { color: ri % 2 === 0 ? C.WHITE : C.OFF_WHITE },
          color: C.TEXT_DARK, fontSize: 9.5, align: ci === 0 ? "left" : "center", bold: ci === 0
        }
      })));
    });
    sl.addTable(tableData, { x: 0.4, y: 1.25, w: 9.0, colW, border: { pt: 0.5, color: C.BORDER } });

    card(sl, 0.4, 5.15, 9.2, 0.42, C.TEAL_LIGHT, C.TEAL);
    sl.addText("💡 Khuyến nghị: LangGraph (complex stateful) + Google ADK (cloud-native, A2A) + CrewAI (multi-agent rapid dev) + LlamaIndex (document RAG)", {
      x: 0.5, y: 5.15, w: 9.0, h: 0.42, fontSize: 10.5, color: C.DARK_TEAL, align: "center", valign: "middle", bold: true
    });
  }

  // ════════════════════════════════════════
  // S20 — LANGGRAPH vs ADK
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "LangGraph vs Google ADK — So sánh sâu", "Hai lựa chọn hàng đầu cho production — cập nhật 5/2026");

    const items = [
      { label: "Triết lý",        lg: "Graph DSL — low-level control",       adk: "Code-first SDK — high-level" },
      { label: "Tốc độ dev",      lg: "Chậm hơn (verbose boilerplate)",       adk: "Nhanh hơn (patterns sẵn)" },
      { label: "Interoperability",lg: "LangSmith / Langfuse",                 adk: "A2A native + OpenTelemetry" },
      { label: "Cloud",           lg: "Cloud-agnostic",                       adk: "Tối ưu Google Cloud/Vertex" },
      { label: "Multimodal",      lg: "Cần tích hợp thêm",                    adk: "✅ Native text/audio/video" },
      { label: "State persist",   lg: "✅ Built-in checkpointing + time-travel", adk: "Session state pluggable" },
      { label: "Validation loop", lg: "✅ Self-validate qua conditional edges", adk: "Cần agent validator riêng" },
      { label: "Học tập",         lg: "Community lớn (27k monthly searches)",  adk: "Growing (Apr 2025 launch)" },
    ];

    // Table headers
    card(sl, 0.4, 1.22, 9.2, 0.42, C.NAVY, C.NAVY);
    sl.addText("Tiêu chí",    { x: 0.4,  y: 1.22, w: 2.2, h: 0.42, fontSize: 11.5, bold: true, color: C.WHITE, align: "center", valign: "middle" });
    sl.addText("LangGraph",   { x: 2.6,  y: 1.22, w: 3.4, h: 0.42, fontSize: 11.5, bold: true, color: C.WHITE, align: "center", valign: "middle" });
    sl.addText("Google ADK",  { x: 6.0,  y: 1.22, w: 3.6, h: 0.42, fontSize: 11.5, bold: true, color: C.TEAL,  align: "center", valign: "middle" });

    items.forEach((item, i) => {
      const y = 1.72 + i * 0.44;
      const bg = i % 2 === 0 ? C.WHITE : C.OFF_WHITE;
      card(sl, 0.4, y, 2.2, 0.42, bg, C.BORDER);
      card(sl, 2.6, y, 3.4, 0.42, bg, C.BORDER);
      card(sl, 6.0, y, 3.6, 0.42, bg, C.BORDER);
      sl.addText(item.label, { x: 0.5, y, w: 2.0, h: 0.42, fontSize: 10, bold: true, color: C.TEXT_DARK, valign: "middle" });
      sl.addText(item.lg,    { x: 2.7, y, w: 3.2, h: 0.42, fontSize: 9.5, color: C.TEXT_MID, valign: "middle" });
      sl.addText(item.adk,   { x: 6.1, y, w: 3.4, h: 0.42, fontSize: 9.5, color: C.DARK_TEAL, valign: "middle", bold: item.adk.startsWith("✅") });
    });

    sl.addText("Choose LangGraph: control + auditability · Choose ADK: velocity + cloud-native + A2A", {
      x: 0.4, y: 5.38, w: 9.2, h: 0.22, fontSize: 9.5, color: C.TEXT_MUTED, align: "center", italic: true
    });
  }

  // ════════════════════════════════════════
  // S21 — SECTION 07 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 7, "OSS Applications tiêu biểu", "AutoGPT · MetaGPT · OpenHands · Dify · n8n AI — Nguồn cảm hứng thực tế"); }

  // ════════════════════════════════════════
  // S22 — OSS PROJECTS
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Open Source AI Agent Applications nổi bật (2025–2026)");

    const projects = [
      { name:"AutoGPT",   star:"170k+ ⭐", fw:"Custom",    icon:"🤖", desc:"Agent đầu tiên phổ biến. Tự đặt sub-goals, duyệt web, viết/chạy code. Task automation & research." },
      { name:"MetaGPT",   star:"45k+ ⭐",  fw:"Custom",    icon:"🏢", desc:"Mô phỏng công ty phần mềm. Roles: PM, Architect, Dev, QA. Input requirement → working codebase." },
      { name:"OpenHands", star:"40k+ ⭐",  fw:"LangGraph", icon:"💻", desc:"SWE agent hàng đầu. Đọc code, debug, viết tests, submit PR. Top SWEBENCH benchmark 2025." },
      { name:"Dify",      star:"60k+ ⭐",  fw:"LangChain", icon:"🔧", desc:"Low-code platform xây agent. Workflow editor trực quan, RAG pipeline, API publish. Production-ready." },
      { name:"n8n AI",    star:"50k+ ⭐",  fw:"Custom",    icon:"🔗", desc:"Workflow automation + AI Agent nodes. 400+ service connectors. No-code, self-hosted deploy." },
      { name:"BeeAI",     star:"3k+ ⭐",   fw:"IBM OSS",   icon:"🐝", desc:"IBM OSS framework, hỗ trợ A2A, multi-agent orchestration. Đi kèm Agent Stack cho deploy." },
    ];

    const colors = [C.TEAL, C.ACCENT_1, C.TEAL, C.ACCENT_1, C.TEAL, C.ACCENT_1];
    projects.forEach((p, i) => {
      const col = i % 3; const row = Math.floor(i / 3);
      const x = 0.4 + col * 3.1; const y = 1.25 + row * 2.02;
      card(sl, x, y, 2.95, 1.88, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y, w: 2.95, h: 0.48, fill: { color: colors[i] }, line: { color: colors[i] } });
      sl.addText(p.icon + " " + p.name, { x: x + 0.1, y, w: 1.85, h: 0.48, fontSize: 13, bold: true, color: C.WHITE, valign: "middle" });
      sl.addText(p.star, { x: x + 2.0, y, w: 0.85, h: 0.48, fontSize: 8.5, color: C.WHITE, align: "right", valign: "middle" });
      sl.addText("FW: " + p.fw, { x: x + 0.1, y: y + 0.52, w: 2.75, h: 0.24, fontSize: 8.5, color: colors[i], bold: true });
      sl.addText(p.desc, { x: x + 0.1, y: y + 0.76, w: 2.75, h: 1.0, fontSize: 9.5, color: C.TEXT_MID });
    });
  }

  // ════════════════════════════════════════
  // S23 — SECTION 08 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 8, "Định hướng ứng dụng tại Cyber Eye", "OCR Agent · DMS Agent · ERP Agent · AXA Workflow Agent"); }

  // ════════════════════════════════════════
  // S24 — OCR + DMS
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Ứng dụng 1 & 2: OCR Agent + DMS Agent", "Nâng tầm sản phẩm xử lý tài liệu với Agentic capabilities");

    const apps = [
      { title:"📄  OCR Intelligent Agent", color: C.TEAL, caps: [
        ["Layout Understanding",   "Nhận biết bảng, heading, multi-column — vượt qua OCR truyền thống"],
        ["Multi-modal Extraction",  "Vision LLM (GPT-4V/Gemini) + OCR engine — độ chính xác cao hơn 40%"],
        ["Self-correction Loop",    "Agent tự kiểm tra & retry với strategy khác nếu confidence thấp"],
        ["Entity Extraction",       "Auto extract: ngày, tên, số tiền, mã số từ văn bản đã trích xuất"],
        ["Human-in-the-loop",       "Escalate human reviewer khi confidence < threshold cấu hình"],
      ], stack: "LangGraph + LlamaIndex + Azure OCR/Tesseract + Chroma DB" },
      { title:"🗂️  DMS Intelligent Agent", color: C.ACCENT_1, caps: [
        ["Auto Classification",    "Phân loại tài liệu: hợp đồng, hóa đơn, báo cáo — không cần tag thủ công"],
        ["Smart Semantic Search",   "Hỏi bằng ngôn ngữ tự nhiên: 'Hợp đồng với đối tác X năm 2025'"],
        ["Document Q&A",            "Hỏi đáp trực tiếp trên nội dung: 'Điều khoản thanh toán hợp đồng này?'"],
        ["Workflow Trigger",        "Tự động trigger khi phát hiện tài liệu mới hoặc deadline sắp đến"],
        ["Version Intelligence",    "So sánh 2 phiên bản, highlight thay đổi quan trọng tự động"],
      ], stack: "LlamaIndex + Elasticsearch + Pinecone + PostgreSQL" },
    ];

    apps.forEach((a, i) => {
      const x = 0.4 + i * 4.72;
      card(sl, x, 1.22, 4.52, 4.0, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y: 1.22, w: 4.52, h: 0.52, fill: { color: a.color }, line: { color: a.color } });
      sl.addText(a.title, { x: x + 0.12, y: 1.22, w: 4.28, h: 0.52, fontSize: 14, bold: true, color: C.WHITE, valign: "middle" });
      a.caps.forEach(([k, v], j) => {
        sl.addShape("ellipse", { x: x + 0.15, y: 1.9 + j * 0.56, w: 0.12, h: 0.12, fill: { color: a.color }, line: { color: a.color } });
        sl.addText(k + ":", { x: x + 0.35, y: 1.85 + j * 0.56, w: 1.38, h: 0.28, fontSize: 9.5, bold: true, color: a.color });
        sl.addText(v, { x: x + 0.35, y: 2.1 + j * 0.56, w: 4.05, h: 0.28, fontSize: 9, color: C.TEXT_MID });
      });
      sl.addText("Stack: " + a.stack, { x: x + 0.12, y: 5.0, w: 4.28, h: 0.2, fontSize: 8.5, color: C.TEXT_MUTED, italic: true });
    });
  }

  // ════════════════════════════════════════
  // S25 — ERP + AXA
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Ứng dụng 3 & 4: ERP Agent + AXA Workflow Agent");

    const apps = [
      { title:"🏢  ERP / Enterprise Agent", color: C.TEAL, caps: [
        ["Natural Language Query", "Hỏi dữ liệu bằng tiếng Việt: 'Doanh thu Q1/2026 của phòng kinh doanh?'"],
        ["Auto Data Entry",        "Nhập liệu từ tài liệu scan vào hệ thống ERP tự động"],
        ["Anomaly Detection",      "Phát hiện bất thường: kế toán, tồn kho, nhân sự — alert ngay"],
        ["Report Generation",      "Tổng hợp báo cáo định kỳ từ nhiều nguồn dữ liệu"],
        ["Process Advisor",        "Gợi ý tối ưu quy trình từ phân tích lịch sử vận hành"],
      ], stack: "LangGraph + Text-to-SQL + RAG + BI connectors" },
      { title:"⚙️  AXA Workflow Agent", color: C.ACCENT_1, caps: [
        ["Intelligent Routing",    "Tự phân tích hồ sơ và định tuyến đúng người xử lý"],
        ["Exception Handling",     "Nhận diện & xử lý trường hợp ngoại lệ ngoài rule cứng"],
        ["SLA Monitoring",         "Theo dõi SLA, cảnh báo và escalate trước khi breach"],
        ["Audit Trail AI",         "Phân tích luồng phê duyệt, đề xuất bottleneck tự động"],
        ["Predictive Completion",  "Dự đoán thời gian hoàn thành từ lịch sử quy trình"],
      ], stack: "CrewAI + LangGraph + BPMN engine integration + PostgreSQL" },
    ];

    apps.forEach((a, i) => {
      const x = 0.4 + i * 4.72;
      card(sl, x, 1.22, 4.52, 4.0, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y: 1.22, w: 4.52, h: 0.52, fill: { color: a.color }, line: { color: a.color } });
      sl.addText(a.title, { x: x + 0.12, y: 1.22, w: 4.28, h: 0.52, fontSize: 14, bold: true, color: C.WHITE, valign: "middle" });
      a.caps.forEach(([k, v], j) => {
        sl.addShape("ellipse", { x: x + 0.15, y: 1.9 + j * 0.56, w: 0.12, h: 0.12, fill: { color: a.color }, line: { color: a.color } });
        sl.addText(k + ":", { x: x + 0.35, y: 1.85 + j * 0.56, w: 1.38, h: 0.28, fontSize: 9.5, bold: true, color: a.color });
        sl.addText(v, { x: x + 0.35, y: 2.1 + j * 0.56, w: 4.05, h: 0.28, fontSize: 9, color: C.TEXT_MID });
      });
      sl.addText("Stack: " + a.stack, { x: x + 0.12, y: 5.0, w: 4.28, h: 0.2, fontSize: 8.5, color: C.TEXT_MUTED, italic: true });
    });
  }

  // ════════════════════════════════════════
  // S26 — ROADMAP
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Lộ trình triển khai AI Agent tại Cyber Eye", "3 giai đoạn từ PoC đến production scale (2026–2027)");

    const phases = [
      { phase:"Phase 1", period:"Q2–Q3 2026", label:"Foundation & PoC", color: C.TEAL,
        tasks:["Research & chọn LLM platform (OpenAI/Gemini/self-hosted)", "Setup LangGraph + LlamaIndex dev environment", "PoC #1: OCR Agent — intelligent extraction pilot", "PoC #2: DMS Document Q&A — internal knowledge base", "Đánh giá quality, latency, chi phí vận hành"] },
      { phase:"Phase 2", period:"Q4 2026–Q1 2027", label:"Integration & Scale", color: C.ACCENT_1,
        tasks:["Tích hợp OCR Agent vào pipeline xử lý tài liệu production", "Deploy DMS Smart Search & auto-classification", "ERP Agent: Text-to-SQL cho báo cáo tự động", "AXA Workflow: Intelligent routing & SLA monitoring", "Xây dựng monitoring, logging, observability stack"] },
      { phase:"Phase 3", period:"Q2–Q4 2027", label:"Advanced & Optimize", color: C.TEAL,
        tasks:["Multi-agent orchestration xuyên suốt hệ sinh thái", "Self-improving agents với feedback loop", "Fine-tuning LLM riêng cho domain nội bộ Cyber Eye", "Advanced analytics trên agent performance & ROI", "Mở rộng ra nghiệp vụ mới — AXA Enterprise"] },
    ];

    phases.forEach((p, i) => {
      const x = 0.4 + i * 3.1;
      card(sl, x, 1.22, 2.95, 4.05, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y: 1.22, w: 2.95, h: 0.62, fill: { color: p.color }, line: { color: p.color } });
      sl.addText(p.phase, { x: x + 0.1, y: 1.22, w: 2.75, h: 0.3, fontSize: 10, bold: true, color: C.WHITE, valign: "bottom" });
      sl.addText(p.period, { x: x + 0.1, y: 1.48, w: 2.75, h: 0.26, fontSize: 8.5, color: C.WHITE });
      sl.addText(p.label,  { x: x + 0.1, y: 1.95, w: 2.75, h: 0.32, fontSize: 12, bold: true, color: p.color });
      p.tasks.forEach((t, j) => {
        sl.addText(t, { x: x + 0.1, y: 2.34 + j * 0.54, w: 2.75, h: 0.48, fontSize: 9.5, color: C.TEXT_MID });
      });
    });

    card(sl, 0.4, 5.35, 9.2, 0.26, C.TEAL_LIGHT, C.TEAL);
    sl.addText("KPI đo lường mỗi phase: Accuracy · Latency · Cost per task · User satisfaction · ROI", {
      x: 0.55, y: 5.35, w: 9.0, h: 0.26, fontSize: 10, color: C.DARK_TEAL, valign: "middle", bold: true
    });
  }

  // ════════════════════════════════════════
  // S27 — SECTION 09 DIVIDER
  // ════════════════════════════════════════
  { const sl = pres.addSlide(); addSectionSlide(sl, 9, "Thách thức & Kết luận", "Rủi ro kỹ thuật · Khuyến nghị · Tài liệu tham khảo"); }

  // ════════════════════════════════════════
  // S28 — CHALLENGES
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Thách thức & Rủi ro trong Agentic AI");

    const challenges = [
      { icon:"🌀", title:"Hallucination Amplification",  risk:"Cao",
        desc:"Trong agentic loop, 1 hallucination cascade qua nhiều bước gây sai lệch nghiêm trọng.",
        mit:"Validation node sau critical step; confidence scoring; human checkpoint định kỳ" },
      { icon:"💸", title:"Chi phí & Latency",            risk:"Trung-Cao",
        desc:"Multi-step gọi LLM nhiều lần → chi phí tăng theo cấp số nhân; P99 latency vài phút.",
        mit:"Caching, early termination, dùng model nhỏ cho sub-tasks, async processing" },
      { icon:"🔒", title:"Prompt Injection (Security)",  risk:"Cao",
        desc:"Attacker nhúng instruction vào documents/web content agent đọc → hành động không mong muốn.",
        mit:"Input sanitization, tool permission scoping, sandbox execution, audit log đầy đủ" },
      { icon:"🔁", title:"Vòng lặp vô hạn",             risk:"Trung",
        desc:"Agent stuck trong loop, liên tục retry hành động thất bại mà không thoát ra.",
        mit:"Max iteration limit, exponential backoff, fallback to human agent tự động" },
      { icon:"⚖️", title:"Pháp lý & Dữ liệu nhạy cảm", risk:"Cao",
        desc:"Agent có thể expose dữ liệu khách hàng sang LLM bên thứ 3 (OpenAI, Google).",
        mit:"Data anonymization trước khi gửi API; on-premise LLM; PII detection pipeline" },
      { icon:"📉", title:"Consistency & Reliability",    risk:"Trung",
        desc:"LLM stochastic — cùng input ra output khác nhau, khó đảm bảo consistency production.",
        mit:"Temperature=0, structured output (JSON schema), deterministic post-processing" },
    ];

    challenges.forEach((c, i) => {
      const col = i % 2; const row = Math.floor(i / 2);
      const x = 0.4 + col * 4.72; const y = 1.25 + row * 1.42;
      card(sl, x, y, 4.52, 1.28, C.WHITE, C.BORDER);
      sl.addShape("rect", { x, y, w: 0.08, h: 1.28, fill: { color: C.TEAL }, line: { color: C.TEAL } });
      sl.addText(c.icon + " " + c.title, { x: x + 0.18, y: y + 0.06, w: 3.1, h: 0.34, fontSize: 11.5, bold: true, color: C.TEXT_DARK });
      sl.addText("Mức độ: " + c.risk, { x: x + 3.35, y: y + 0.06, w: 1.08, h: 0.34, fontSize: 9, color: C.TEAL, bold: true, align: "right" });
      sl.addText(c.desc, { x: x + 0.18, y: y + 0.44, w: 4.26, h: 0.38, fontSize: 9.5, color: C.TEXT_MID });
      sl.addText("→ " + c.mit, { x: x + 0.18, y: y + 0.92, w: 4.26, h: 0.3, fontSize: 9, color: C.ACCENT_1, italic: true });
    });
  }

  // ════════════════════════════════════════
  // S29 — CONCLUSION
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.NAVY };
    sl.addShape("rect", { x: 0, y: 0, w: 0.2, h: 5.625, fill: { color: C.TEAL }, line: { color: C.TEAL } });
    sl.addShape("ellipse", { x: 7.5, y: -0.5, w: 4, h: 4, fill: { color: C.TEAL, transparency: 93 }, line: { color: C.TEAL, transparency: 91 } });

    sl.addText("Kết luận & Khuyến nghị", { x: 0.42, y: 0.22, w: 7.5, h: 0.6, fontSize: 26, bold: true, color: C.WHITE });

    const takeaways = [
      { icon:"🧠", text:"AI Agent = paradigm shift quan trọng nhất trong AI ứng dụng 2023–nay: vượt xa LLM đơn thuần về khả năng thực thi",               color: C.TEAL },
      { icon:"🏗️", text:"LangGraph cho complex stateful workflows · Google ADK cho cloud-native + A2A · CrewAI cho rapid multi-agent dev",               color: C.TEAL },
      { icon:"📋", text:"IBM chuẩn hóa 7 components: Perception · Memory · Reasoning · Planning · Action · Learning · Communication",                    color: C.TEAL },
      { icon:"📄", text:"OCR + DMS là điểm khởi đầu lý tưởng cho Cyber Eye — tận dụng sản phẩm hiện có, ROI rõ ràng & đo lường được",                  color: C.TEAL },
      { icon:"⚠️", text:"Bắt đầu với PoC nhỏ, đo lường kỹ (accuracy/latency/cost), sau đó scale — không rush production với rủi ro cao",               color: C.TEAL },
    ];
    takeaways.forEach((t, i) => {
      sl.addShape("rect", { x: 0.42, y: 1.0 + i * 0.88, w: 9.1, h: 0.75, fill: { color: "0D2236" }, line: { color: C.TEAL, width: 0.75 } });
      sl.addShape("rect", { x: 0.42, y: 1.0 + i * 0.88, w: 0.08, h: 0.75, fill: { color: C.TEAL }, line: { color: C.TEAL } });
      sl.addText(t.icon, { x: 0.6, y: 1.0 + i * 0.88, w: 0.55, h: 0.75, fontSize: 20, align: "center", valign: "middle" });
      sl.addText(t.text, { x: 1.2, y: 1.0 + i * 0.88, w: 8.2, h: 0.75, fontSize: 11.5, color: C.WHITE, valign: "middle" });
    });

    if (fs.existsSync(LOGO_PATH)) {
      sl.addImage({ path: LOGO_PATH, x: 8.5, y: 0.15, w: 1.12, h: 1.1 });
    }
    sl.addText("Cyber Eye  ·  cybereye.vn  ·  Tháng 5, 2026", {
      x: 0.42, y: 5.28, w: 9.1, h: 0.3, fontSize: 10, color: "4A7A9B", align: "center"
    });
  }

  // ════════════════════════════════════════
  // S30 — REFERENCES (bổ sung theo yêu cầu)
  // ════════════════════════════════════════
  {
    const sl = pres.addSlide();
    sl.background = { color: C.WHITE };
    addSlideHeader(sl, "Tài liệu tham khảo & Nguồn trích dẫn", "Các nguồn chính sử dụng trong nghiên cứu này — truy cập tháng 5/2026");

    const refs = [
      { cat:"IBM Think — AI Agents", color: C.TEAL, items:[
        "[1] IBM. What are AI Agents? ibm.com/think/topics/ai-agents (2026)",
        "[2] IBM. What are Components of AI Agents? ibm.com/think/topics/components-of-ai-agents (2026)",
        "[3] IBM. What is Agentic Architecture? ibm.com/think/topics/agentic-architecture (2025)",
        "[4] IBM. What is Tool Calling? ibm.com/think/topics/tool-calling (2026)",
        "[5] IBM. The 2026 Guide to AI Agents. ibm.com/think/ai-agents (2026)",
      ]},
      { cat:"Giao thức & Protocols", color: C.ACCENT_1, items:[
        "[6] Anthropic. Model Context Protocol. modelcontextprotocol.io (Nov 2024)",
        "[7] Google / Linux Foundation. A2A Protocol. a2a-protocol.org (Apr 2025)",
        "[8] IBM Research. Agent Communication Protocol (ACP). research.ibm.com (May 2025)",
        "[9] Camunda. MCP, ACP, and A2A — Inter-agent Communication. camunda.com (2025)",
        "[10] DeepLearning.AI. A2A: The Agent2Agent Protocol Course. deeplearning.ai (2026)",
      ]},
      { cat:"Frameworks & Tools", color: C.TEAL, items:[
        "[11] LangChain. LangGraph Documentation. langchain-ai.github.io/langgraph (2025)",
        "[12] Google. ADK Documentation. google.github.io/adk-docs (Apr 2025)",
        "[13] CrewAI. crewAI Documentation. docs.crewai.com (2025)",
        "[14] ZenML. Google ADK vs LangGraph. zenml.io/blog/google-adk-vs-langgraph (2025)",
        "[15] Atla AI. Best AI Agent Frameworks 2025. atla-ai.com/post/ai-agent-frameworks",
      ]},
      { cat:"Research Papers", color: C.ACCENT_1, items:[
        "[16] Yao S. et al. ReAct: Synergizing Reasoning and Acting in Language Models. ICLR 2023",
        "[17] Masterman T. et al. (IBM/Neudesic). Landscape of Emerging AI Agent Architectures. arXiv:2404.11584 (2024)",
        "[18] Xu B. AI Agent Systems: Architectures, Applications, Evaluation. arXiv:2601.01743 (2026)",
        "[19] IBMi Guide to Agentic AI Systems. ibm.com/think/architectures/patterns/agentic-ai (2025)",
        "[20] gurusup.com. Best Multi-Agent Frameworks 2026. gurusup.com/blog (May 2026)",
      ]},
    ];

    refs.forEach((r, i) => {
      const x = 0.4 + (i % 2) * 4.72;
      const y = 1.22 + Math.floor(i / 2) * 2.12;
      card(sl, x, y, 4.52, 2.0, C.OFF_WHITE, C.BORDER);
      sl.addShape("rect", { x, y, w: 4.52, h: 0.38, fill: { color: r.color }, line: { color: r.color } });
      sl.addText(r.cat, { x: x + 0.1, y, w: 4.32, h: 0.38, fontSize: 11, bold: true, color: C.WHITE, valign: "middle" });
      r.items.forEach((item, j) => {
        sl.addText(item, { x: x + 0.1, y: y + 0.42 + j * 0.32, w: 4.32, h: 0.3, fontSize: 8.5, color: C.TEXT_MID });
      });
    });
  }

  await pres.writeFile({ fileName: "agentic_ai_v3.pptx" });
  console.log("✅ Done! v3 built.");
}

build().catch(e => { console.error(e); process.exit(1); });
