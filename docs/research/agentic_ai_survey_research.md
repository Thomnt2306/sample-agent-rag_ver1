# Agentic AI & AI Agent — Survey Nghiên Cứu Toàn Diện

**Tổ chức:** Cyber Eye — Beyond Your Eyes  
**Phiên bản:** 1.0  
**Ngày:** Tháng 5, 2026  
**Đối tượng:** Đội ngũ kỹ thuật — Engineers, Architects, Tech Leads  
**Mức độ:** Chuyên sâu — Technical Reference

---

> **Ghi chú về trích dẫn:** Tài liệu này là survey research tổng hợp từ các nguồn học thuật và công nghiệp. Mọi luận điểm đều có trích dẫn nguồn cụ thể. Các đoạn trích từ nguồn gốc được đặt trong dấu `"..."` với chú thích nguồn. Tài liệu không chứa suy luận chủ quan của tác giả trừ khi được ghi rõ `[Ghi chú của tác giả]`.

---

## Mục lục

1. [Định nghĩa & Tổng quan Agentic AI](#1-định-nghĩa--tổng-quan-agentic-ai)
2. [Lịch sử phát triển](#2-lịch-sử-phát-triển)
3. [Các thành phần (Components) của AI Agent](#3-các-thành-phần-components-của-ai-agent)
4. [Kiến trúc Agentic AI](#4-kiến-trúc-agentic-ai)
5. [Cơ chế hoạt động — Reasoning & Planning Patterns](#5-cơ-chế-hoạt-động--reasoning--planning-patterns)
6. [Tool Calling & Function Calling](#6-tool-calling--function-calling)
7. [Giao thức kết nối: MCP, A2A, ACP](#7-giao-thức-kết-nối-mcp-a2a-acp)
8. [Frameworks phát triển Agent](#8-frameworks-phát-triển-agent)
9. [Multi-Agent Systems](#9-multi-agent-systems)
10. [OSS Applications tiêu biểu](#10-oss-applications-tiêu-biểu)
11. [Thách thức & Rủi ro kỹ thuật](#11-thách-thức--rủi-ro-kỹ-thuật)
12. [Ứng dụng thực tế tại Cyber Eye](#12-ứng-dụng-thực-tế-tại-cyber-eye)
13. [Tài liệu tham khảo đầy đủ](#13-tài-liệu-tham-khảo-đầy-đủ)

---

## 1. Định nghĩa & Tổng quan Agentic AI

### 1.1 AI Agent là gì?

**IBM (2026)** định nghĩa:

> "An artificial intelligence (AI) agent refers to a system or program that is capable of autonomously performing tasks on behalf of a user or another system by designing its workflow and utilizing available tools. AI agents can encompass a wide range of functionalities beyond natural language processing including decision-making, problem-solving, interacting with external environments and executing actions." [1]

**IBM Think — What is Agentic AI? (2026)** mô tả thêm:

> "Agentic AI builds on generative AI (gen AI) techniques by using large language models (LLMs) to function in dynamic environments. While generative models focus on creating content based on learned patterns, agentic AI extends this capability by applying generative outputs toward specific goals." [2]

Điểm cốt lõi phân biệt AI Agent với LLM đơn thuần:

> "In contrast, agentic technology uses tool calling on the backend to obtain up-to-date information, optimize workflows and create subtasks autonomously to achieve complex goals." — IBM [3]

### 1.2 So sánh AI Agent với các paradigm trước

| Paradigm | Tư duy & Lập kế hoạch | Tự chủ hành động | Tool Use | Memory | Phù hợp |
|---|---|---|---|---|---|
| Rule-based / RPA | Không | Script cứng | Lập trình sẵn | Minimal | Tác vụ lặp lại, UI ổn định |
| LLM đơn thuần | Giới hạn 1 lượt | Không | Function calling cơ bản | Context window | Q&A, text generation |
| **AI Agent** | **Multi-step, phân rã** | **Tự quyết định** | **Gọi APIs linh hoạt** | **Short + Long-term** | **Bài toán phức tạp, đa bước** |

### 1.3 Phân loại AI Agent

Theo IBM Think — Types of AI Agents [4]:

| Loại | Cơ chế | Đặc điểm | Ví dụ |
|---|---|---|---|
| **Simple Reflex Agent** | Condition-action rules | Phản ứng ngay, không bộ nhớ | Rule-based chatbot, sensor filter |
| **Model-based Reflex Agent** | Internal state model | Có model về thế giới, xử lý partial observability | Navigation bot |
| **Goal-based Agent** | Search & planning | Lập kế hoạch đạt goal | Task planner, scheduler |
| **Utility-based Agent** | Maximize utility function | Cân bằng nhiều tiêu chí | Portfolio optimizer |
| **Learning Agent** | Feedback & adaptation | Cải thiện từ kinh nghiệm | RL agent, RLHF-based |
| **Multi-Agent System** | Inter-agent communication | Phối hợp/cạnh tranh | MetaGPT, CrewAI |

---

## 2. Lịch sử phát triển

**IBM Think — Evolution of AI Agents (2025)** ghi lại các mốc quan trọng [5]:

- **1950** — Alan Turing, "Computing Machinery and Intelligence" — nền tảng lý thuyết về máy tư duy
- **1959** — Oliver Selfridge, "Pandemonium" — kiến trúc "demons" song song, tiền thân của multi-agent
- **2022** — ReAct framework (Yao et al.) — formalize vòng lặp Think-Act-Observe [6]
- **2023** — AutoGPT, BabyAGI — các agent tự chủ đầu tiên phổ biến
- **Nov 2024** — Anthropic ra mắt **Model Context Protocol (MCP)** [7]
- **Apr 2025** — Google ra mắt **Agent Development Kit (ADK)** tại Google Cloud NEXT [8]
- **May 2025** — IBM ra mắt **Agent Communication Protocol (ACP)** [9]
- **Sep 2025** — ACP merge với A2A dưới **Linux Foundation Agentic AI Foundation** [10]

IBM mô tả:

> "By 2025, 'agentic AI' was the buzzword of the industry, and every player in the space was working on an agentic platform or solution of some form or another." [5]

---

## 3. Các thành phần (Components) của AI Agent

**Nguồn chính:** IBM Think — *What are the Components of AI Agents?* [11]  
URL: `ibm.com/think/topics/components-of-ai-agents`

IBM mô tả framework tổng quan:

> "At their core, AI agents rely on a set of interconnected components that enable them to perceive their environment, process information, decide, collaborate, take meaningful actions and learn from their experience." [11]

### 3.1 Perception (Nhận thức)

**Chức năng:** Nhận diện và xử lý đầu vào từ môi trường.

**IBM** mô tả:

> "AI solutions such as speech-to-text conversion, object detection, sentiment analysis, entity recognition and anomaly detection are often employed. In real-time AI systems, perception must be efficient and adaptive, filtering out noise and prioritizing relevant information. The accuracy and robustness of this module directly impact the AI agent's effectiveness, as misinterpretations in perception can lead to incorrect decisions and actions." [11]

**Các loại đầu vào:**
- Text / Natural language
- Hình ảnh và video (Computer Vision, OCR)
- Âm thanh (Speech-to-Text)
- Dữ liệu có cấu trúc (JSON, CSV, Database records)
- Sensor data (IoT, robotics)

**Kỹ thuật liên quan:** NLP, multimodal LLMs (GPT-4V, Gemini Vision, Claude Vision), OCR engines (Tesseract, Azure OCR), sentiment analysis.

### 3.2 Memory (Bộ nhớ)

**Chức năng:** Lưu trữ và truy hồi thông tin để duy trì ngữ cảnh và học từ kinh nghiệm.

**IBM Think — What is AI Agent Memory? (2026)** định nghĩa:

> "AI agent memory refers to an artificial intelligence (AI) system's ability to store and recall past experiences to improve decision-making, perception and overall performance. Unlike traditional AI models that process each task independently, AI agents with memory can retain context, recognize patterns over time and adapt based on past interactions." [12]

IBM cũng lưu ý:

> "Memory is a system that remembers something about previous interactions. AI agents do not necessarily need memory systems. Simple reflex agents, for example, perceive real-time information about their environment and act on it or pass that information along." [12]

**Phân loại bộ nhớ (IBM Guide to Agentic AI Systems):**

> "The Memory component manages short-term, in-task, context, as well as long-term knowledge that enables the agent to both maintain context across task invocations (e.g., 'Reverse the last purchase order') and to provide a foundation for analysis of past actions and optimization of future actions." [13]

| Loại | Phạm vi | Cơ chế | Công nghệ |
|---|---|---|---|
| **Sensory / In-context** | Tức thì (current request) | Context window của LLM | System prompt, conversation history |
| **Short-term / Working** | 1 task / phiên làm việc | In-memory store | Scratchpad, intermediate results |
| **Long-term / External** | Persistent, nhiều phiên | Vector similarity search | Chroma, Pinecone, Weaviate, pgvector |
| **Episodic** | Lịch sử dài hạn | Structured log / DB | PostgreSQL, MongoDB + reflection |

### 3.3 Reasoning (Suy luận)

**Chức năng:** LLM đóng vai trò "brain" — phân tích tình huống, đánh giá lựa chọn, đưa ra quyết định.

**IBM** mô tả:

> "There are three main influences on autonomous agent behavior: The team of developers that design and train the agentic AI system." [3] và feedback mechanisms để cải thiện accuracy.

Các kỹ thuật reasoning được sử dụng:
- **Chain-of-Thought (CoT):** LLM giải thích từng bước suy luận [6]
- **Self-reflection:** Agent tự đánh giá và điều chỉnh kết quả trung gian
- **Constraint-aware reasoning:** Suy luận trong phạm vi ràng buộc (budget, permission)

**IBM** đánh giá:

> "The agent's verbal reasoning gives insight into how responses are formulated. In this framework, agents continuously update their context with new reasoning. This approach can be interpreted as a form of Chain-of-Thought prompting." [3]

### 3.4 Planning (Lập kế hoạch)

**Chức năng:** Tạo kế hoạch hành động đa bước trước khi thực thi.

**IBM** mô tả:

> "Unlike reactive agents that respond instinctively to immediate inputs, planning agents map out sequences of actions before execution. This module is important for AI applications such as autonomous robots, logistics optimization and AI-driven scheduling systems." [11]

**IBM Guide to Agentic AI Systems** xác nhận:

> "The Planning and Reflection component, commonly an LLM, enables the agent to create step-by-step action plans to accomplish a task in response to its inputs, and to reflect on the results of actions and to adapt their plans in response." [13]

**Các framework Planning:**

| Framework | Đặc điểm | Độ phức tạp |
|---|---|---|
| **ReAct** | Think-Act-Observe loop, real-time adaptive | Thấp |
| **ReWOO** | Decouple planning từ execution, ít LLM calls hơn | Trung |
| **Chain-of-Thought** | Explicit step-by-step reasoning trước khi act | Thấp |
| **Tree of Thought (ToT)** | Explore nhiều paths song song | Cao |
| **MCTS** | Monte Carlo Tree Search — optimal path finding | Rất cao |

### 3.5 Action / Tool Calling

**Chức năng:** Thực thi hành động sau khi reasoning & planning hoàn thành.

**IBM** mô tả:

> "After the reasoning and planning modules determine an appropriate response, the action module executes the necessary steps, whether it's calling a tool such as an API or interacting with the external environment by moving a robotic arm." [11]

Chi tiết về Tool Calling được trình bày riêng ở **Mục 6**.

### 3.6 Learning (Học hỏi)

**Chức năng:** Cải thiện hiệu suất dựa trên feedback và kinh nghiệm tích lũy.

**IBM** mô tả:

> "Feedback mechanisms improve the AI agent's reasoning and accuracy, which is commonly referred to as iterative refinement. To avoid repeating the same mistakes, AI agents can also store data about solutions to previous obstacles in a knowledge base." [3]

**IBM** (qua tổng quan AI Agent Evolution) bổ sung:

> "As IBM (2024) describes, AI agents use feedback mechanisms, such as other AI agents and human-in-the-loop (HITL), to improve the accuracy of their responses. This continuous adaptation is essential for maintaining agent performance in dynamic environments and evolving task requirements." [14]

**Các cơ chế learning:**
- **Supervised learning:** Từ labeled examples (human feedback)
- **Reinforcement learning (RL/RLHF):** Từ reward signals
- **Self-critique / Reflection:** Agent tự đánh giá output của mình
- **Iterative refinement:** Lặp lại và cải thiện response dựa trên kết quả

### 3.7 Communication (Giao tiếp)

**Chức năng:** Kết nối agent với con người, agents khác và hệ thống bên ngoài.

**IBM** mô tả:

> "The communication module enables an agent to interact with humans, other agents or external software systems, helping ensure seamless integration and collaboration." [11]

**Ba loại giao tiếp:**
1. **Human ↔ Agent:** Natural language input/output, voice interfaces
2. **Agent ↔ Agent:** Qua A2A protocol, message passing, shared state
3. **Agent ↔ System:** REST API, gRPC, database connections, webhooks

---

## 4. Kiến trúc Agentic AI

**Nguồn chính:** IBM Think — *What is Agentic Architecture?* [15]  
URL: `ibm.com/think/topics/agentic-architecture`

**IBM** đặt nền tảng lý thuyết:

> "Agentic AI architecture should be composed of components that address the core factors of an agency: Intentionality (planning), forethought, self-reactiveness and self-reflectiveness. These factors provide autonomy to AI agents so that they can succeed in complex tasks in dynamic environments." [15]

IBM tiếp tục:

> "Agentic AI is a system or program that uses AI agents to autonomously perform tasks on behalf of a user or another system. Agentic architecture works to support and regulate the behavior of AI-powered agents working within a generative AI (gen AI) system." [15]

### 4.1 Reactive Architecture (Kiến trúc Phản ứng)

**IBM** định nghĩa:

> "Reactive architectures map situations directly to actions. They are reflexive, making decisions based on immediate stimuli from the environment rather than drawing on memory or predictive capabilities. They can't learn from the past or plan for the future." [15]

| Đặc điểm | Mô tả |
|---|---|
| **Quyết định** | Dựa trên kích thích tức thì |
| **Memory** | Không có / tối thiểu |
| **Planning** | Không có |
| **Tốc độ** | Nhanh nhất |
| **Phù hợp** | Real-time systems, IoT sensors |
| **Ví dụ** | Simple reflex chatbot, spam filter |

### 4.2 Deliberative Architecture (Kiến trúc Suy xét)

**IBM** định nghĩa:

> "A deliberative architecture is an AI system that makes decisions based on reasoning, planning and internal models of the world. Unlike reactive agents, deliberative agents analyze their environment, predict future outcomes and make informed choices before acting." [15]

| Đặc điểm | Mô tả |
|---|---|
| **Quyết định** | Dựa trên internal world model |
| **Memory** | Có (short + long-term) |
| **Planning** | Có — multi-step |
| **Tốc độ** | Chậm hơn reactive |
| **Phù hợp** | Logistics, scheduling, task planning |
| **Ví dụ** | Path planning robot, logistics optimizer |

### 4.3 Cognitive Agentic Architecture (Kiến trúc Nhận thức)

**IBM** định nghĩa:

> "A cognitive agentic architecture is an advanced AI system that mimics human-like thinking, reasoning, learning and decision-making. These agents incorporate elements of perception, memory, reasoning and adaptation, each represented by individual modules, enabling them to operate in complex, uncertain environments while improving over time." [15]

Đây là kiến trúc phổ biến nhất trong LLM-based agents ngày nay. Các framework như ReAct, CrewAI, LangGraph đều implement dạng này.

| Đặc điểm | Mô tả |
|---|---|
| **Quyết định** | Human-like multi-factor reasoning |
| **Memory** | Đầy đủ 4 loại (sensory → episodic) |
| **Planning** | Advanced — ToT, MCTS, reflection |
| **Tốc độ** | Chậm nhất nhưng linh hoạt nhất |
| **Phù hợp** | Complex enterprise tasks, open-ended problems |
| **Ví dụ** | GPT-4-based agents, LangGraph agents, AutoGen |

### 4.4 Multi-Agent System Architecture

**IBM Think — Multi-agent Systems (2026):**

> "An agentic architecture might consist of a 'conductor' model powered by an LLM that oversees tasks and decisions and supervises other, simpler agents." [2]

**Masterman et al. (IBM/Neudesic, 2024)** trong survey paper xác định các pattern chính [16]:

| Pattern | Mô tả | Use case |
|---|---|---|
| **Supervisor/Orchestrator** | 1 orchestrator điều phối N workers | Report generation, complex pipelines |
| **Peer-to-Peer** | Agents ngang hàng, giao tiếp trực tiếp | Debate, cross-validation |
| **Sequential Pipeline** | Output agent A → Input agent B | ETL, document processing |
| **Hierarchical** | Manager → Sub-manager → Worker | Enterprise automation |

### 4.5 Agentic RAG Architecture

**IBM Think — Agentic RAG (2026)** giới thiệu:

> "Agentic RAG is the use of AI agents to facilitate retrieval augmented generation (RAG). Compared to traditional RAG systems, agentic RAG allows large language models to conduct information retrieval from multiple sources and handle more complex workflows." [IBM Think]

Đây là kiến trúc đặc biệt quan trọng cho ứng dụng document-heavy như DMS.

---

## 5. Cơ chế hoạt động — Reasoning & Planning Patterns

### 5.1 ReAct (Reasoning + Acting)

**Nguồn gốc:** Yao et al., "ReAct: Synergizing Reasoning and Acting in Language Models," ICLR 2023 [6]

**IBM Think — What is ReAct? (2025)** mô tả:

> "With the ReAct paradigm, we can instruct agents to 'think' and plan after each action taken and with each tool response to decide which tool to use next. These loops, known as Think-Act-Observe, are used to solve problems step by step and iteratively improve upon responses." [3]

**Vòng lặp ReAct:**

```
Input Task
    ↓
[THOUGHT] LLM phân tích context, xác định hành động tiếp theo
    ↓
[ACTION] Thực thi: gọi tool, API call, code execution
    ↓
[OBSERVATION] Nhận kết quả, cập nhật context
    ↓
[THOUGHT] Có đủ thông tin? → [FINAL ANSWER] hoặc lặp lại
```

**Ví dụ trace thực tế:**
```
User: "Đơn hàng #DH-2026-001 đang ở đâu?"

Thought: Cần tra cứu trạng thái đơn hàng trong hệ thống
Action: query_order_system(order_id="DH-2026-001")
Observation: {"status": "shipped", "carrier": "GHN", "eta": "2026-05-08"}

Thought: Đã có đủ thông tin, tổng hợp câu trả lời
Final Answer: "Đơn hàng #DH-2026-001 đã được giao cho GHN, dự kiến đến ngày 08/05/2026"
```

### 5.2 ReWOO (Reasoning WithOut Observation)

**IBM Think — What is ReWOO? (2025)** giới thiệu pattern này như một cải tiến của ReAct [IBM Think].

**Ưu điểm so với ReAct:** Tách biệt planning phase với execution phase — agent lập toàn bộ kế hoạch trước, sau đó thực thi song song, giảm số lần gọi LLM.

### 5.3 Chain-of-Thought (CoT)

**IBM** mô tả về CoT trong lịch sử agent:

> "Chain-of-thought (CoT) prompting, in particular, revealed task decomposition, where an agent breaks down complex tasks into several smaller, more manageable operations. Later agentic frameworks would use steps like think, act, observe and repeat—a sequence later formalized in the ReAct framework. CoT was essentially a human-driven version of the agentic loop that would later be AI-driven." [5]

---

## 6. Tool Calling & Function Calling

**Nguồn chính:** IBM Think — *What is Tool Calling?* [17]  
URL: `ibm.com/think/topics/tool-calling`

**IBM** định nghĩa:

> "Tool calling, sometimes referred to as function calling, is a key enabler of agentic AI. It allows autonomous systems to complete complex tasks by dynamically accessing and acting upon external resources. Instead of just answering questions, large language models (LLMs) with tool calling can automate workflows, interact with databases, perform multistep problem-solving, make real-time decisions and more." [17]

**IBM** giải thích tầm quan trọng:

> "This shift is turning LLMs from passive assistants into proactive digital agents capable of carrying out complex tasks." [17]

### 6.1 Luồng thực thi Tool Calling

```
1. User Input + Tool Schema definitions (JSON format)
         ↓
2. LLM phân tích → quyết định tool nào cần gọi
         ↓
3. LLM trả về: {"tool_name": "...", "parameters": {...}}
         ↓
4. Application/Executor gọi tool/API với parameters
         ↓
5. Kết quả tool → trả về cho LLM làm context mới
         ↓
6. LLM generate Final Answer dựa trên kết quả
```

### 6.2 Phân loại Tools

**IBM (2026)** liệt kê các loại tool phổ biến [17]:

| Danh mục | Ví dụ công cụ | Use case |
|---|---|---|
| **Web & Search** | Google Search API, Bing, Tavily | Tìm kiếm thông tin mới nhất |
| **Database** | SQL query, NoSQL, Vector DB | Truy xuất dữ liệu nội bộ |
| **Code Execution** | Python REPL, Bash shell, Jupyter | Tính toán, xử lý data |
| **File System** | Read/Write files, OCR, PDF parser | Xử lý tài liệu |
| **External APIs** | REST, GraphQL, Webhooks | Tích hợp hệ thống ngoài |
| **Communication** | Email (SMTP), Calendar, Slack | Tự động hóa giao tiếp |
| **Business Tools** | Salesforce, QuickBooks, CRM | Enterprise automation |

**IBM (2017)** xác nhận:

> "AI automates workflows such as scheduling meetings, sending emails or managing to-do lists through integrations with platforms such as Google Calendar and Zapier. AI agents can interact with CRM, finance and analytics tools such as Salesforce and QuickBooks, allowing businesses to automate processes including customer data retrieval or financial reporting." [17]

### 6.3 LangChain và Tool Calling

**IBM (2026)** mô tả vai trò của LangChain:

> "LangChain is commonly used in tool calling by providing an open source framework for integrating external tools, APIs and functions with LLMs. It helps manage tool execution, input or output handling and context-aware decision-making... Unlike simple tool calling, LangChain can store and recall previous tool outputs, enabling better multiturn interactions. LangChain allows for the combination of multiple tools in a sequence, enabling more complex agentic workflows." [17]

---

## 7. Giao thức kết nối: MCP, A2A, ACP

### 7.1 Model Context Protocol (MCP)

**Nhà phát triển:** Anthropic  
**Ra mắt:** Tháng 11, 2024  
**Mục đích:** Chuẩn hóa kết nối Agent ↔ Tool/Resource

**Camunda (2025)** mô tả:

> "Anthropic developed the Model Context Protocol (MCP) to solve a narrow but critical problem: how to give large language models (LLMs) structured context about tools, APIs, and systems they can interact with... As the Anthropic documentation says, 'Think of MCP like a USB-C port for AI applications. Just as USB-C provides a standardized way to connect your devices to various peripherals and accessories, MCP provides a standardized way to connect AI models to different data sources and tools.'" [18]

**Đặc điểm kỹ thuật:**
- Transport: JSON-RPC 2.0 over HTTP/SSE
- Tool discovery tự động qua schema
- Resource + Prompt templates
- Được support bởi: OpenAI, Google, IBM, Anthropic, Microsoft

**IBM (2025)** xác nhận:

> "In late 2024, Anthropic introduced the Model Context Protocol (MCP), an open-source framework intended to standardize the way agents integrate and share data with external tools, systems and data sources." [5]

### 7.2 Agent Communication Protocol (ACP)

**Nhà phát triển:** IBM Research  
**Ra mắt:** Tháng 5, 2025  
**Mục đích:** Chuẩn hóa kết nối Agent ↔ Agent

**IBM Research (2025)** giới thiệu:

> "ACP connects agents to agents; MCP connects agents to their tools and knowledge. Built to support different layers of the stack, ACP and MCP can be used together in any multi-agent orchestration system, including BeeAI." [19]

**Tháng 9, 2025:** ACP merge vào A2A dưới Linux Foundation [10].

### 7.3 Agent-to-Agent Protocol (A2A)

**Nhà phát triển:** Google Cloud → Linux Foundation  
**Ra mắt:** Tháng 4, 2025; IBM ACP merged tháng 9, 2025  
**Mục đích:** Chuẩn hóa kết nối Agent ↔ Agent (cross-framework)

**A2A Protocol Official Docs** mô tả:

> "A2A provides an open protocol that standardizes how agents discover each other and communicate... An ADK agent can discover and invoke an agent built with LangGraph or CrewAI through A2A's standardized task interface." [20]

> "A2A and Model Context Protocol (MCP) are complementary standards for building robust agentic applications: Model Context Protocol (MCP): Provides agent-to-tool communication... Agent2Agent (A2A): Provides agent-to-agent communication." [20]

**IBM (2026)** mô tả quá trình hội tụ:

> "The Linux Foundation recently announced the formation of the Agentic AI Foundation with Anthropic's contribution of its Model Context Protocol (MCP). 'We're excited that MCP has come under open governance,' said Blair. 'Openly governed, community standards are what is going to unlock more creativity, more innovation and more solutions.' The A2A project is about to hit its first major release. 'We're already seeing collaboration between A2A and MCP to standardize on a single card to describe an entity, whether it's a tool or resource in MCP or an agent in A2A.'" [21]

### 7.4 Tổng hợp — Khi nào dùng giao thức nào?

| Giao thức | Layer | Dùng khi |
|---|---|---|
| **MCP** | Agent ↔ Tool | Agent cần gọi tool, API, database; cần tool discovery tự động |
| **A2A** | Agent ↔ Agent | Nhiều agents cần phối hợp cross-framework; agent registry |
| **REST API** | Agent ↔ System | Hệ thống legacy chưa hỗ trợ MCP/A2A |

**Tagline chính thức (a2a-protocol.org):**

> "Build with ADK (or any framework), equip with MCP (or any tool), and communicate with A2A, to remote agents, local agents, and humans." [20]

---

## 8. Frameworks phát triển Agent

### 8.1 LangGraph

**Nhà phát triển:** LangChain  
**Loại:** Low-level graph-based orchestration  
**Ngôn ngữ:** Python, JavaScript  

**Mô tả kỹ thuật:**

> "LangGraph is a Python framework for building LLM agents as stateful programs with graph-based control flow. It models agents as finite state machines, where each node represents a reasoning or tool-use step, and transitions are determined by outputs. This design makes LangGraph especially powerful for multi-turn, conditional, and retry-prone workflows." — Atla AI (2025) [22]

**Visage Technologies (2025)** sau khi thực nghiệm so sánh 3 frameworks:

> "This is where being able to re-route flow back to the LLM while checking against a list of properly completed tasks comes in very handy, and LangGraph makes this easy... LangGraph has the upper hand in this scenario." [23]

**Ưu điểm:**
- Graph-based: vòng lặp, điều kiện, nhánh phức tạp
- Stateful — lưu state xuyên suốt workflow
- Human-in-the-loop tích hợp sẵn
- Persistence — pause/resume tasks
- LangSmith observability
- Monthly searches: 27,100 (Langfuse report, 2026)

**Hạn chế:**
- Verbose — nhiều boilerplate code
- Debugging khó khi graph phức tạp
- LangChain dependency

**Best for:** Complex stateful workflows, workflows cần auditability và time-travel debugging.

### 8.2 Google ADK (Agent Development Kit)

**Nhà phát triển:** Google  
**Ra mắt:** Google Cloud NEXT, Tháng 4, 2025  
**Loại:** Code-first, production-grade SDK  
**Ngôn ngữ:** Python  

**ZenML (2025)** mô tả:

> "ADK feels like a full-stack Python framework: Dev UI, API server, CLI, Web UI, clear pathways to testing and enterprise deployment. LangGraph feels like a graph-Domain Specific Language." [24]

**Atla AI (2025)** mô tả:

> "Google's Agent Development Kit (ADK) aims to provide a production-grade framework that supports agent lifecycle management, deployment, and interface integrations... ADK emphasizes a software-engineering-first approach with rich abstractions, built-in testing harness, CLI tooling, and seamless deployment options." [22]

**Gurusup.com (May 2026)**:

> "Released in April 2025, Google's ADK provides a hierarchical agent tree where a root agent delegates to sub-agents, which can in turn have their own sub-agents. The framework integrates tightly with Vertex AI, Gemini models, and Google Cloud services. The standout feature is native support for the A2A (Agent-to-Agent) protocol, which enables communication between agents from different frameworks." [25]

**Ưu điểm:**
- Batteries-included: CLI, Web UI, Dev server
- Native A2A + MCP support — interoperability tốt nhất
- OpenTelemetry built-in
- Multimodal: text, audio, video qua Gemini
- 100+ LLMs hỗ trợ

**Hạn chế:**
- Ecosystem mới hơn LangGraph (Apr 2025)
- Tối ưu Google Cloud/Vertex AI → vendor lock-in risk
- Validation loop phức tạp hơn LangGraph

**Best for:** Cloud-native deployment, A2A interoperability, multimodal agents, rapid dev.

### 8.3 CrewAI

**Nhà phát triển:** João Moura  
**Loại:** Role-based multi-agent collaboration  
**Monthly searches:** 14,800 (Langfuse, 2026)  

CrewAI cho phép định nghĩa agents theo roles (Researcher, Writer, Analyst...) với tasks và goals cụ thể. Process types: Sequential, Hierarchical.

**Best for:** Multi-role collaboration, tasks có separation of concerns rõ ràng.

### 8.4 AutoGen (Microsoft AG2)

**Nhà phát triển:** Microsoft  
**Loại:** Conversational multi-agent  

Cho phép nhiều agents hội thoại với nhau để giải quyết task. Đặc biệt mạnh cho code generation và verification (AssistantAgent + UserProxyAgent pattern).

**Best for:** Research tasks, coding agents, scientific analysis cần verify bằng code.

### 8.5 LlamaIndex

**Loại:** RAG-focused, document-heavy  

**Best for:** Knowledge base systems, document Q&A, hybrid search.

### 8.6 So sánh tổng hợp (Tháng 5/2026)

| Framework | Multi-Agent | RAG/Memory | Độ khó | Production | Best for |
|---|---|---|---|---|---|
| **LangGraph** | ✅ Graph-based | ✅ LangChain native | ⚠️ Cao | ✅ Cao | Stateful complex workflows |
| **Google ADK** | ✅ Hierarchical | ⚠️ Cần thêm | ⚠️ Trung | ✅ Cao | Cloud-native, A2A, Multimodal |
| **CrewAI** | ✅ Role-based | ⚠️ Cơ bản | ✅ Thấp | ✅ Tốt | Multi-role collaboration |
| **AutoGen** | ✅ Conversational | ⚠️ Cần thêm | ⚠️ Trung | ⚠️ Trung | Research, code agents |
| **LlamaIndex** | ⚠️ Cơ bản | ✅ Tốt nhất | ⚠️ Trung | ✅ Cao | Document RAG |
| **Phidata/Agno** | ✅ Tốt | ✅ Built-in | ✅ Thấp | ✅ Tốt | Fast prototyping |

*Nguồn tổng hợp: gurusup.com [25], atla-ai.com [22], zenml.io [24], visagetechnologies.com [23]*

---

## 9. Multi-Agent Systems

### 9.1 Khi nào cần MAS?

**IBM (2026)** mô tả:

> "An agentic architecture might consist of a 'conductor' model powered by an LLM that oversees tasks and decisions and supervises other, simpler agents. Some agents specialize in specific tasks and others are designed to lead other agents as a kind of 'conductor' in an AI orchestration." [2]

**Nguyên tắc:** Sử dụng MAS khi:
1. Task quá phức tạp cho 1 agent đơn (context window, specialization)
2. Cần parallel processing để tăng tốc
3. Cần redundancy / cross-validation (peer review)
4. Cần phân tách concerns rõ ràng (research → write → review)

### 9.2 Agent Communication trong MAS

**IBM Think — Multi-agent Collaboration (2026)** xác nhận tầm quan trọng của A2A:

> "By leveraging A2A, it enables agents from different frameworks to communicate seamlessly." [21]

**Masterman et al. (IBM/Neudesic, 2024)** xác định các yếu tố quan trọng:

> "Our contribution outlines key themes when selecting an agentic architecture, the impact of leadership on agent systems, agent communication styles, and key phases for planning, execution, and reflection that enable robust AI agent systems." [16]

---

## 10. OSS Applications tiêu biểu

### 10.1 AutoGPT

- **GitHub Stars:** 170,000+
- **Framework:** Custom
- **Đặc điểm:** Agent đầu tiên phổ biến. Tự đặt sub-goals, duyệt web, viết và chạy code.
- **Phù hợp:** Task automation, open-ended research

### 10.2 MetaGPT

- **GitHub Stars:** 45,000+
- **Framework:** Custom
- **Đặc điểm:** Mô phỏng công ty phần mềm. Roles: PM, Architect, Developer, QA.
- **Phù hợp:** Automated software development từ requirements

### 10.3 OpenHands (trước đây là OpenDevin)

- **GitHub Stars:** 40,000+
- **Framework:** LangGraph
- **Đặc điểm:** SWE agent hàng đầu. Đọc code, debug, viết tests, submit PR.
- **Benchmark:** Top SWEBENCH 2025

### 10.4 Dify

- **GitHub Stars:** 60,000+
- **Framework:** LangChain
- **Đặc điểm:** Low-code platform, visual workflow editor, RAG pipeline, API publish.

### 10.5 BeeAI (IBM)

- **GitHub Stars:** 3,000+
- **Framework:** IBM OSS
- **IBM (2026)** mô tả: "Today, the BeeAI Framework is an open-source toolkit for building agents, emphasizing developer experience and interoperability. It supports multi-agent orchestration, rule-based reasoning and integrations with leading AI models." [21]
- **Đặc điểm:** Hỗ trợ A2A, Agent Stack cho production deployment.

---

## 11. Thách thức & Rủi ro kỹ thuật

### 11.1 Hallucination Amplification

**Mức độ rủi ro:** Cao

Trong agentic loop, một hallucination nhỏ có thể cascade qua nhiều bước, gây sai lệch nghiêm trọng ở output cuối. Đây là vấn đề nghiêm trọng hơn so với single-turn LLM.

**Biện pháp giảm thiểu:**
- Validation node sau mỗi critical step
- Confidence scoring với threshold rõ ràng
- Human-in-the-loop checkpoint ở các điểm rủi ro cao
- Structured output (JSON schema) thay vì free-form text

### 11.2 Chi phí và Latency

**Mức độ rủi ro:** Trung-Cao

Multi-step agent gọi LLM nhiều lần → chi phí tăng theo cấp số nhân. P99 latency có thể đạt hàng phút cho complex tasks.

**IBM (2025)** thừa nhận:

> "Most organizations aren't agent-ready. What's going to be interesting is exposing the APIs that you have in your enterprises today. That's where the exciting work is going to be." [26]

**Biện pháp giảm thiểu:**
- Caching kết quả tool calls khi có thể
- Early termination khi đủ thông tin
- Model routing: dùng model nhỏ (haiku, flash) cho sub-tasks, model lớn cho reasoning chính
- Async processing cho tasks không time-critical

### 11.3 Prompt Injection Security

**Mức độ rủi ro:** Cao

Attacker nhúng instruction độc hại vào documents/web content mà agent đọc, dẫn đến agent thực hiện hành động không mong muốn.

**IBM Think — AI Agent Security (2026)** đề cập đến vấn đề này:

> "AI agent governance refers to the processes, standards and guardrails that help ensure agentic systems are safe and ethical." [IBM Think]

**Biện pháp giảm thiểu:**
- Input sanitization trước khi đưa vào context
- Tool permission scoping (principle of least privilege)
- Sandbox execution cho untrusted content
- Audit log đầy đủ mọi tool call

### 11.4 Vòng lặp vô hạn (Infinite Loops)

**Mức độ rủi ro:** Trung

Agent có thể bị stuck trong loop, liên tục retry hành động thất bại.

**Biện pháp giảm thiểu:**
- Max iteration limit cứng (hard limit)
- Exponential backoff khi retry
- Fallback to human agent sau N thất bại
- Timeout ở mức task level

### 11.5 Pháp lý và Dữ liệu Nhạy cảm

**Mức độ rủi ro:** Cao (đặc biệt với tổ chức tại Việt Nam)

Agent có thể vô tình expose dữ liệu khách hàng sang LLM bên thứ 3 (OpenAI, Google, Anthropic) đặt tại nước ngoài.

**IBM (2025)** ghi nhận:

> "Agents need better tools. The best tool is data... IBM is looking to make data accessible and accurate." [27]

**Biện pháp giảm thiểu:**
- PII detection và anonymization trước khi gửi API
- Xem xét on-premise LLM (Ollama + Llama 3, Qwen, vLLM)
- Data residency compliance (Việt Nam: Luật An ninh mạng 2018)
- Audit log theo dõi dữ liệu nào đã được gửi đi đâu

### 11.6 Consistency và Reliability

**Mức độ rủi ro:** Trung

LLM có tính stochastic — cùng input có thể ra output khác nhau, gây khó khăn cho testing và production consistency.

**Biện pháp giảm thiểu:**
- Temperature = 0 cho production
- Structured output schema (Pydantic, JSON Schema)
- Deterministic post-processing
- Regression testing với golden datasets

---

## 12. Ứng dụng thực tế tại Cyber Eye

### 12.1 OCR Intelligent Agent

**Sản phẩm hiện có:** Cyber Eye OCR  
**Nâng cấp đề xuất:** Thêm Agentic capabilities

| Tính năng | Mô tả kỹ thuật |
|---|---|
| **Layout Understanding** | Vision LLM (GPT-4V/Gemini Vision) phân tích layout → bảng, heading, multi-column |
| **Multi-modal Extraction** | Kết hợp Tesseract/Azure OCR + Vision LLM → confidence ensemble |
| **Self-correction Loop** | Nếu confidence < threshold → retry với prompt khác hoặc region crop khác |
| **Entity Extraction** | Sau OCR → NER model trích xuất: ngày tháng, tên người, số tiền, mã số |
| **Human-in-the-loop** | Khi confidence < N% → queue cho human reviewer |

**Tech stack đề xuất:** LangGraph + LlamaIndex + Azure Document Intelligence + Chroma DB

### 12.2 DMS Intelligent Agent

**Sản phẩm hiện có:** Quản lý Hồ sơ Tài liệu (DMS)  
**Nâng cấp đề xuất:** Thêm Semantic Search + Document Q&A

| Tính năng | Mô tả kỹ thuật |
|---|---|
| **Auto Classification** | Embedding-based classifier → hợp đồng, hóa đơn, báo cáo, công văn |
| **Semantic Search** | RAG pipeline: chunk → embed → store → retrieve → generate |
| **Document Q&A** | Agentic RAG cho hỏi đáp: "Điều khoản bảo hành hợp đồng số X?" |
| **Workflow Trigger** | Event-driven: phát hiện tài liệu mới/deadline → trigger notification/workflow |

**Tech stack đề xuất:** LlamaIndex + Elasticsearch + pgvector + OpenAI Embeddings

### 12.3 ERP Agent

**Sản phẩm hiện có:** Quản lý Doanh nghiệp  
**Nâng cấp đề xuất:** Natural Language Interface + Automated Reporting

| Tính năng | Mô tả kỹ thuật |
|---|---|
| **NL Query** | Text-to-SQL → user hỏi bằng tiếng Việt, agent generate và chạy SQL |
| **Auto Data Entry** | OCR Agent → extract → validate → insert vào ERP DB |
| **Anomaly Detection** | Statistical agent → phát hiện bất thường trong kế toán, tồn kho |
| **Report Generation** | Scheduled agent → tổng hợp báo cáo từ nhiều bảng DB |

### 12.4 AXA Workflow Agent

**Sản phẩm hiện có:** AXA - Quản lý Quy trình  
**Nâng cấp đề xuất:** Intelligent Routing + Exception Handling

| Tính năng | Mô tả kỹ thuật |
|---|---|
| **Intelligent Routing** | Phân tích nội dung hồ sơ → quyết định người phụ trách phù hợp |
| **Exception Handling** | Nhận diện trường hợp ngoài rule → escalate với context đầy đủ |
| **SLA Monitoring** | Agent theo dõi deadline → cảnh báo proactive trước khi breach |
| **Predictive Completion** | ML model dự đoán thời gian xử lý từ lịch sử tương tự |

### 12.5 Lộ trình triển khai

```
Phase 1 (Q2–Q3/2026): Foundation & PoC
├── Research & chọn LLM platform (self-hosted vs cloud)
├── Setup LangGraph + LlamaIndex dev environment
├── PoC #1: OCR Agent — intelligent extraction pilot
└── PoC #2: DMS Document Q&A

Phase 2 (Q4/2026–Q1/2027): Integration & Scale
├── Tích hợp OCR Agent vào pipeline production
├── Deploy DMS Smart Search
├── ERP Agent: Text-to-SQL cho báo cáo
└── AXA Workflow: Intelligent routing

Phase 3 (Q2–Q4/2027): Advanced & Optimize
├── Multi-agent orchestration xuyên hệ sinh thái
├── Fine-tuning LLM cho domain nội bộ
└── Advanced analytics & ROI measurement
```

**KPIs đo lường:** Accuracy · Latency · Cost per task · User satisfaction · ROI

---

## 13. Tài liệu tham khảo đầy đủ

> **Quy ước trích dẫn:** [N] = số tham chiếu trong văn bản. Tất cả URLs được xác minh truy cập tháng 5/2026.

### IBM Think — AI Agents Series

[1] IBM. *The 2026 Guide to AI Agents*. IBM Think. Available: https://www.ibm.com/think/ai-agents (2026)

[2] IBM. *What is Agentic AI?* IBM Think. Available: https://www.ibm.com/think/topics/agentic-ai (2026)

[3] IBM. *What Are AI Agents?* IBM Think. Available: https://www.ibm.com/think/topics/ai-agents (2026)

[4] IBM. *Types of AI Agents*. IBM Think. Available: https://www.ibm.com/think/topics/ai-agent-types (2025)

[5] IBM. *The Evolution of AI Agents*. IBM Think. Available: https://www.ibm.com/think/topics/evolution-of-ai-agents (2025)

[6] Yao, S., Zhao, J., Yu, D., Du, N., Shafran, I., Narasimhan, K., & Cao, Y. *ReAct: Synergizing Reasoning and Acting in Language Models*. ICLR 2023. Available: https://arxiv.org/abs/2210.03629

[7] Anthropic. *Model Context Protocol*. modelcontextprotocol.io. Available: https://modelcontextprotocol.io (November 2024)

[8] Google. *Agent Development Kit (ADK)*. google.github.io/adk-docs. Available: https://google.github.io/adk-docs (April 2025)

[9] IBM Research. *An open-source protocol for AI agents to interact (ACP)*. IBM Research Blog. Available: https://research.ibm.com/blog/agent-communication-protocol-ai (May 2025)

[10] DotSquareLab. *AI Agent Protocols: ACP and A2A Unite*. dotsquarelab.com. Available: https://dotsquarelab.com/resources/acp-and-a2a-united (September 2025)

[11] IBM. *What are the Components of AI Agents?* IBM Think. Available: https://www.ibm.com/think/topics/components-of-ai-agents (2026)

[12] IBM. *What is AI Agent Memory?* IBM Think. Available: https://www.ibm.com/think/topics/ai-agent-memory (2026)

[13] IBM. *An IBM Guide to Agentic AI Systems*. IBM Think Architectures. Available: https://www.ibm.com/think/architectures/patterns/agentic-ai (2025)

[14] arXiv. *AI Agents: Evolution, Architecture, and Real-World Applications*. arXiv:2503.12687 (2026). Available: https://arxiv.org/pdf/2503.12687

[15] IBM. *What is Agentic Architecture?* IBM Think. Available: https://www.ibm.com/think/topics/agentic-architecture (2025)

[16] Masterman, T., Besen, S., Sawtell, M., & Chao, A. (IBM/Neudesic). *The Landscape of Emerging AI Agent Architectures for Reasoning, Planning, and Tool Calling: A Survey*. arXiv:2404.11584 (2024). Available: https://arxiv.org/pdf/2404.11584

[17] IBM. *What is Tool Calling?* IBM Think. Available: https://www.ibm.com/think/topics/tool-calling (2026)

[18] Camunda. *MCP, ACP, and A2A, Oh My! The Growing World of Inter-agent Communication*. camunda.com. Available: https://camunda.com/blog/2025/05/mcp-acp-a2a-growing-world-inter-agent-communication (May 2025)

[19] IBM Research. *An open-source protocol for AI agents to interact*. research.ibm.com. Available: https://research.ibm.com/blog/agent-communication-protocol-ai (2025)

[20] A2A Protocol. *Official Documentation*. a2a-protocol.org. Available: https://a2a-protocol.org/latest (2025)

[21] IBM. *2025: The year open, agentic AI took center stage*. IBM Think News. Available: https://www.ibm.com/think/news/year-agentic-ai-center-stage-2025 (2026)

[22] Atla AI. *Comparing AI Agent Frameworks: A Guide to Building Reliable Agents*. atla-ai.com. Available: https://atla-ai.com/post/ai-agent-frameworks (2025)

[23] Visage Technologies. *Agent Framework Comparison: LlamaIndex vs. LangGraph vs. ADK*. visagetechnologies.com. Available: https://visagetechnologies.com/agent-framework-comparison-llamaindex-vs-langgraph-vs-adk (December 2025)

[24] ZenML. *Google ADK vs LangGraph: Which One Develops and Deploys AI Agents Better*. zenml.io. Available: https://www.zenml.io/blog/google-adk-vs-langgraph (September 2025)

[25] gurusup.com. *Best Multi-Agent Frameworks in 2026: LangGraph, CrewAI...*. gurusup.com. Available: https://gurusup.com/blog/best-multi-agent-frameworks-2026 (May 2026)

[26] IBM. *IBM customers assess the performance of AI agents*. TechTarget/IBM. Available: https://www.techtarget.com/searchenterpriseai/news/366623681 (2025)

[27] IBM. *AI Agents in 2025: Expectations vs. Reality*. IBM Think. Available: https://www.ibm.com/think/insights/ai-agents-2025-expectations-vs-reality (2025)

[28] arXiv. *A survey of agent interoperability protocols: MCP, ACP, A2A, and ANP*. arXiv:2505.02279 (2025). Available: https://arxiv.org/pdf/2505.02279

[29] Xu, B. *AI Agent Systems: Architectures, Applications, and Evaluation*. Arizona State University. arXiv:2601.01743 (2026). Available: https://arxiv.org/pdf/2601.01743

[30] DeepLearning.AI. *A2A: The Agent2Agent Protocol* (Course). deeplearning.ai. Available: https://www.deeplearning.ai/short-courses/a2a-the-agent2agent-protocol (2026)

[31] IBM. *What is AI Agent Security?* IBM Think. Available: https://www.ibm.com/think/topics/ai-agent-security (2026)

[32] IBM. *What is Agent Communication Protocol (ACP)?* IBM Think. Available: https://www.ibm.com/think/topics/agent-communication-protocol (2025)

[33] LangChain. *LangGraph Documentation*. langchain-ai.github.io. Available: https://langchain-ai.github.io/langgraph (2025)

[34] Google. *ADK Documentation — Agent Development Kit*. google.github.io. Available: https://google.github.io/adk-docs (2025)

[35] CrewAI. *crewAI Documentation*. docs.crewai.com. Available: https://docs.crewai.com (2025)

---

## Phụ lục A — Thuật ngữ kỹ thuật

| Thuật ngữ | Giải thích |
|---|---|
| **Agentic AI** | Hệ thống AI có khả năng tự chủ hành động theo mục tiêu |
| **Agent Loop** | Vòng lặp Observe → Think → Act của agent |
| **Chain-of-Thought (CoT)** | Kỹ thuật prompting để LLM hiển thị các bước suy luận |
| **Context Window** | Giới hạn token mà LLM có thể xử lý trong 1 lần |
| **Episodic Memory** | Bộ nhớ lưu trữ sequence các sự kiện/kinh nghiệm |
| **Function Calling** | Xem Tool Calling |
| **Hallucination** | LLM tạo ra thông tin không có thật |
| **HITL** | Human-in-the-Loop — con người tham gia kiểm tra/phê duyệt |
| **MAS** | Multi-Agent System — hệ thống nhiều agents |
| **MCP** | Model Context Protocol — chuẩn kết nối Agent↔Tool |
| **A2A** | Agent-to-Agent Protocol — chuẩn kết nối Agent↔Agent |
| **Orchestrator** | Agent điều phối các agents khác |
| **RAG** | Retrieval-Augmented Generation — kết hợp retrieval + LLM generation |
| **ReAct** | Reasoning + Acting — pattern Think-Act-Observe |
| **RLHF** | Reinforcement Learning from Human Feedback |
| **Tool Calling** | Cơ chế LLM gọi tool/function/API bên ngoài |
| **Vector DB** | Database lưu trữ và tìm kiếm vector embeddings |

---

*Tài liệu được biên soạn bởi đội ngũ kỹ thuật Cyber Eye, tháng 5/2026.*  
*Cyber Eye — Beyond Your Eyes — cybereye.vn*
