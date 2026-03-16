(function () {
  const workspace = document.querySelector(".workspace-grid");
  if (!workspace) {
    return;
  }

  const apiBase = workspace.dataset.apiBaseBase || workspace.dataset.apiBase || "";
  const chatMessages = document.getElementById("chatMessages");
  const timeline = document.getElementById("timeline");
  const knowledgePanel = document.getElementById("knowledgePanel");
  const intentPanel = document.getElementById("intentPanel");
  const serviceRequestPanel = document.getElementById("serviceRequestPanel");
  const kafkaEventsPanel = document.getElementById("kafkaEventsPanel");
  const finalResponsePanel = document.getElementById("finalResponsePanel");
  const catalogPanel = document.getElementById("catalogPanel");
  const menuPanel = document.getElementById("menuPanel");
  const connectionStatus = document.getElementById("connectionStatus");
  const messageInput = document.getElementById("messageInput");
  const sendMessageButton = document.getElementById("sendMessageButton");
  const guestNameInput = document.getElementById("guestName");
  const roomNumberInput = document.getElementById("roomNumber");

  let chatSessionId = null;
  let connection = null;
  let pollingHandle = null;
  let currentWorkflowId = null;
  let messageKeys = new Set();
  let timelineKeys = new Set();

  const authorRoleCss = {
    1: "guest",
    2: "assistant",
    3: "system"
  };

  const appendChatMessage = (role, text, correlationId) => {
    const key = `${role}:${correlationId}:${text}`;
    if (messageKeys.has(key)) {
      return;
    }

    messageKeys.add(key);
    const node = document.createElement("div");
    node.className = `chat-bubble ${role}`;
    node.textContent = text;
    chatMessages.appendChild(node);
    chatMessages.scrollTop = chatMessages.scrollHeight;
  };

  const appendTimeline = update => {
    const key = update.key || `${update.eventType}:${update.correlationId}:${update.title}`;
    if (timelineKeys.has(key)) {
      return;
    }

    timelineKeys.add(key);
    const item = document.createElement("li");
    item.className = "event-item";
    item.innerHTML = `<h3>${update.title}</h3><p>${update.description}</p>`;
    timeline.prepend(item);
  };

  const renderStack = (container, items, renderer, emptyText) => {
    container.innerHTML = "";

    if (!items || !items.length) {
      const empty = document.createElement("div");
      empty.className = "stack-item";
      empty.innerHTML = `<p>${emptyText}</p>`;
      container.appendChild(empty);
      return;
    }

    items.forEach(item => {
      const node = document.createElement("div");
      node.className = "stack-item";
      node.innerHTML = renderer(item);
      container.appendChild(node);
    });
  };

  const setConnectionStatus = (text, cssClass) => {
    connectionStatus.textContent = text;
    connectionStatus.classList.remove("connected");
    connectionStatus.classList.remove("fallback");

    if (cssClass) {
      connectionStatus.classList.add(cssClass);
    }
  };

  const renderExecution = execution => {
    currentWorkflowId = execution.workflowExecutionId;

    intentPanel.textContent = JSON.stringify(
      {
        intent: execution.intent,
        action: execution.action,
        roomNumber: execution.roomNumber,
        urgency: execution.urgency
      },
      null,
      2
    );

    serviceRequestPanel.textContent = execution.serviceRequest
      ? JSON.stringify(execution.serviceRequest, null, 2)
      : "No service request yet.";

    finalResponsePanel.textContent = execution.finalResponse || "No response yet.";

    renderStack(
      knowledgePanel,
      execution.knowledge,
      item => `<h3>${item.title}</h3><p>${item.text}</p><p><strong>Source:</strong> ${item.sourcePath}</p>`,
      "No knowledge retrieved yet."
    );

    renderStack(
      kafkaEventsPanel,
      execution.events,
      item => `<h3>${item.eventType}</h3><p>${new Date(item.occurredAtUtc).toLocaleTimeString()}</p><pre class="json-block">${escapeHtml(item.payloadJson)}</pre>`,
      "No Kafka events yet."
    );

    execution.events
      .slice()
      .sort((left, right) => new Date(left.occurredAtUtc) - new Date(right.occurredAtUtc))
      .forEach(item => {
        appendTimeline({
          key: item.eventId,
          eventType: item.eventType,
          correlationId: item.correlationId,
          title: item.eventType,
          description: `Kafka event recorded at ${new Date(item.occurredAtUtc).toLocaleTimeString()}.`
        });
      });
  };

  const refreshDemoExecution = async workflowId => {
    if (!workflowId) {
      return;
    }

    const response = await fetch(`${apiBase}/api/demo/execution/${workflowId}`);
    if (!response.ok) {
      return;
    }

    renderExecution(await response.json());
  };

  const syncSessionState = async () => {
    if (!chatSessionId) {
      return;
    }

    const response = await fetch(`${apiBase}/api/chat/session/${chatSessionId}`);
    if (!response.ok) {
      return;
    }

    const session = await response.json();
    (session.messages || []).forEach(message => {
      const role = authorRoleCss[message.authorRole] || "system";
      if (role === "guest") {
        return;
      }

      appendChatMessage(role, message.content, message.correlationId);
    });

    const latestWorkflow = (session.workflows || [])
      .slice()
      .sort((left, right) => new Date(right.startedAtUtc) - new Date(left.startedAtUtc))[0];

    if (latestWorkflow && latestWorkflow.id !== currentWorkflowId) {
      await refreshDemoExecution(latestWorkflow.id);
      return;
    }

    if (latestWorkflow) {
      await refreshDemoExecution(latestWorkflow.id);
    }
  };

  const startPollingFallback = async reason => {
    if (pollingHandle) {
      if (reason) {
        setConnectionStatus(reason, "fallback");
      }
      return;
    }

    setConnectionStatus(reason || "Polling mode", "fallback");
    await syncSessionState();
    pollingHandle = window.setInterval(() => {
      syncSessionState().catch(() => {
        setConnectionStatus("Polling retrying", "fallback");
      });
    }, 1500);
  };

  const ensureConnection = async sessionId => {
    if (!window.signalR) {
      await startPollingFallback("Polling mode");
      return;
    }

    if (!connection) {
      try {
        connection = new signalR.HubConnectionBuilder()
          .withUrl(`${apiBase}/hubs/guest-chat`)
          .withAutomaticReconnect()
          .build();

        connection.on("workflowUpdate", async update => {
          appendTimeline(update);

          if (update.eventType === "GuestResponseGenerated" && update.data && update.data.response) {
            appendChatMessage("assistant", update.data.response, update.correlationId);
          }

          if (update.workflowExecutionId) {
            await refreshDemoExecution(update.workflowExecutionId);
          }
        });

        connection.onreconnected(() => {
          setConnectionStatus("Live updates connected", "connected");
        });

        connection.onclose(async () => {
          await startPollingFallback("Polling mode");
        });

        await connection.start();
        setConnectionStatus("Live updates connected", "connected");
      } catch (error) {
        console.warn("SignalR connection failed. Falling back to polling.", error);
        connection = null;
        await startPollingFallback("Polling mode");
        return;
      }
    }
    try {
      await Promise.race([
        connection.invoke("JoinSession", sessionId),
        new Promise((_, reject) => window.setTimeout(() => reject(new Error("JoinSession timed out.")), 2500))
      ]);
    } catch (error) {
      console.warn("SignalR JoinSession failed. Continuing in polling mode.", error);
      await startPollingFallback("Polling mode");
    }
  };

  const sendMessage = async message => {
    const payload = {
      chatSessionId,
      guestName: guestNameInput.value,
      roomNumber: roomNumberInput.value,
      message
    };

    appendChatMessage("guest", message, `local-${Date.now()}`);

    const response = await fetch(`${apiBase}/api/chat/message`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });

    if (!response.ok) {
      finalResponsePanel.textContent = "Failed to send message.";
      return;
    }

    const accepted = await response.json();
    chatSessionId = accepted.chatSessionId;
    await startPollingFallback("Polling mode");

    ensureConnection(chatSessionId).catch(error => {
      console.warn("Realtime setup failed after accepting the message.", error);
    });
  };

  const loadStaticPanels = async () => {
    const [catalogResponse, menuResponse] = await Promise.all([
      fetch(`${apiBase}/api/catalog/services`),
      fetch(`${apiBase}/api/catalog/menu`)
    ]);

    const [catalog, menu] = await Promise.all([catalogResponse.json(), menuResponse.json()]);

    renderStack(
      catalogPanel,
      catalog.slice(0, 8),
      item => `<h3>${item.name}</h3><p>${item.category} · ${item.availability}</p><p>${item.description}</p>`,
      "No catalog data."
    );

    renderStack(
      menuPanel,
      menu,
      item => `<h3>${item.name}</h3><p>${item.section} · $${item.price}</p><p>${item.description}</p>`,
      "No menu data."
    );
  };

  document.querySelectorAll(".scenario-button").forEach(button => {
    button.addEventListener("click", () => {
      messageInput.value = button.dataset.scenario || "";
      sendMessage(messageInput.value);
    });
  });

  sendMessageButton.addEventListener("click", () => {
    if (!messageInput.value.trim()) {
      return;
    }

    sendMessage(messageInput.value.trim());
    messageInput.value = "";
  });

  loadStaticPanels();
  setConnectionStatus("Ready", null);

  function escapeHtml(input) {
    return String(input)
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;");
  }
})();
