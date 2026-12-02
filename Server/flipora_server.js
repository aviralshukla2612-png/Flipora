/**
 * FLIPORA Online Multiplayer Server
 * Zero external dependencies — built purely on Node.js standard library (http, crypto).
 * Supports RFC-6455 WebSockets + HTTP /health & /stats for Unity ClientWebSocket clients.
 */

const http = require("http");
const https = require("https");
const crypto = require("crypto");

const WS_MAGIC_GUID = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
const MAX_FRAME_BYTES = 1024 * 1024; // 1 MB safety limit
const TURN_SECONDS = 15;
const TURN_GRACE_MS = 2000;
const GEMINI_MODEL = process.env.FLIPORA_GEMINI_MODEL || "gemini-3.5-flash-lite";

// 10 distinct Indian female personalities matching GameModeContext.FemaleRoster
const BOT_PROFILES = [
  { name: "Aanya", avatarIndex: 1, vibe: "Mumbai witty, warm, playful teasing, light Hinglish" },
  { name: "Kiara", avatarIndex: 2, vibe: "confident, sporty card shark, quick comebacks" },
  { name: "Meera", avatarIndex: 3, vibe: "calm, poised strategist, clever dry humor" },
  { name: "Riya", avatarIndex: 4, vibe: "cheerful, expressive, friendly banter" },
  { name: "Ananya", avatarIndex: 5, vibe: "sharp grandmaster energy, hates getting skipped" },
  { name: "Diya", avatarIndex: 6, vibe: "chill late-night gamer, relaxed charm" },
  { name: "Sana", avatarIndex: 7, vibe: "polite Lucknow charm with subtle wit" },
  { name: "Kavya", avatarIndex: 8, vibe: "bold high-roller, loves risky wild plays" },
  { name: "Tara", avatarIndex: 9, vibe: "upbeat, fun competitive energy" },
  { name: "Ishita", avatarIndex: 10, vibe: "cool poker-face strategist, teasing half-smiles" },
];

const PERSONA_POOLS = {
  greeting: [
    "Hey! Let's see what you've got tonight",
    "Ready? Don't go easy on me yaar",
    "Good luck! May the better hand win :)",
    "Chalo, let's play a proper game",
    "Alright, show me your best cards",
  ],
  flirtBanter: [
    "Smooth try, focus on your cards first :)",
    "Acha ji? Beat me on the table first",
    "Nice charm, let's see if your luck matches",
    "Hahaha okay, coffee on winner then?",
    "Distracting me won't save your +4 luck",
  ],
  botAttackedHuman: [
    "Had to do it, sorry not sorry :)",
    "Your turn to pick up a few cards",
    "Caught you at the right moment!",
    "Keep those extra cards safe for me",
    "Wait, don't look at me like that haha",
  ],
  humanAttackedBot: [
    "Arre yaar, why me specifically?",
    "Okay that hurt, remembering that one!",
    "Seriously? Wait for my next turn",
    "Smooth card, not bad at all",
    "Alright, now it's personal haha",
  ],
  unoTension: [
    "Down to the wire now, watch closely",
    "Okay heart rate just went up a little",
    "Last card already? Hold on yaar!",
    "Don't blink or this round ends fast",
    "Close finish coming up :)",
  ],
  casualChat: [
    "Haha nice one!",
    "Wait, I'm actually thinking here",
    "Okay that was clever, I'll admit",
    "Your move looks dangerous right now",
    "Not bad! Let's see how this goes",
  ],
};

function generateNaturalPersonaReply({ botName, userMessage, eventType }) {
  const low = (userMessage || "").toLowerCase();
  let pool = PERSONA_POOLS.casualChat;

  if (low && (low.includes("hi") || low.includes("hey") || low.includes("hello") || low.includes("luck"))) {
    pool = PERSONA_POOLS.greeting;
  } else if (
    low &&
    (low.includes("cute") || low.includes("pretty") || low.includes("coffee") || low.includes("date") || low.includes("chai") || low.includes("smile") || low.includes("miss") || low.includes("like u") || low.includes("like you"))
  ) {
    pool = PERSONA_POOLS.flirtBanter;
  } else if (eventType === "human_attacked_bot") {
    pool = PERSONA_POOLS.humanAttackedBot;
  } else if (eventType === "bot_attacked_human") {
    pool = PERSONA_POOLS.botAttackedHuman;
  } else if (eventType === "uno") {
    pool = PERSONA_POOLS.unoTension;
  } else if (eventType === "opener") {
    pool = PERSONA_POOLS.greeting;
  }

  const pick = pool[crypto.randomInt(pool.length)];
  // Sprinkle subtle individual variation so Aanya vs Sana don't repeat identically
  if (botName === "Sana" && !pick.includes("ji") && crypto.randomInt(3) === 0) {
    return `${pick} :)`;
  }
  return pick;
}

function extractTextFromGeminiInteraction(data) {
  if (!data || typeof data !== "object") return "";
  if (Array.isArray(data.steps)) {
    for (let i = data.steps.length - 1; i >= 0; i--) {
      const step = data.steps[i];
      if (step && step.type === "model_output" && Array.isArray(step.content)) {
        const texts = step.content
          .filter((c) => c && c.type === "text" && typeof c.text === "string")
          .map((c) => c.text.trim())
          .filter(Boolean);
        if (texts.length > 0) return texts.join(" ");
      }
    }
  }
  if (Array.isArray(data.outputs)) {
    const texts = data.outputs
      .filter((o) => o && typeof o.text === "string")
      .map((o) => o.text.trim())
      .filter(Boolean);
    if (texts.length > 0) return texts.join(" ");
  }
  return "";
}

function callGeminiInteractionsApi(payload, apiKey, timeoutMs = 3500) {
  return new Promise((resolve, reject) => {
    const body = JSON.stringify(payload);
    const req = https.request(
      {
        hostname: "generativelanguage.googleapis.com",
        path: "/v1/interactions",
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "x-goog-api-key": apiKey,
          "Content-Length": Buffer.byteLength(body),
        },
        timeout: timeoutMs,
      },
      (res) => {
        let raw = "";
        res.on("data", (chunk) => (raw += chunk));
        res.on("end", () => {
          if (res.statusCode < 200 || res.statusCode >= 300) {
            return reject(new Error(`Gemini HTTP ${res.statusCode}: ${raw.slice(0, 160)}`));
          }
          try {
            const parsed = JSON.parse(raw);
            resolve(extractTextFromGeminiInteraction(parsed));
          } catch (err) {
            reject(err);
          }
        });
      }
    );
    req.on("timeout", () => req.destroy(new Error("Gemini request timeout")));
    req.on("error", reject);
    req.write(body);
    req.end();
  });
}

async function generateBotReply({ botName, playerName, city, eventType, gameContext, userMessage, recentHistory }) {
  const fallback = generateNaturalPersonaReply({ botName, userMessage, eventType });
  const apiKey = process.env.GEMINI_API_KEY;
  if (!apiKey) {
    return { message: fallback, source: "persona" };
  }

  const profile = BOT_PROFILES.find((b) => b.name.toLowerCase() === (botName || "").toLowerCase()) || BOT_PROFILES[0];
  const systemInstruction =
    `You are ${profile.name}, a real young Indian woman (${profile.vibe}) playing a card game (Flipora / UNO rules) against ${playerName || "the player"} in the ${city || "Mumbai"} arena. ` +
    `Reply naturally like texting a friend across a card table: warm, witty, lightly playful/flirty only when natural, grounded in the game. ` +
    `Strict rules: 1) Reply in 4 to 12 words max (under 80 ASCII chars). 2) Casual Indian English with at most one natural Hindi/Hinglish word like yaar, arre, chalo, acha. ` +
    `3) NEVER use cringey pickup lines, 'hey handsome', 'bad boy', 'steal your heart', or Unicode emojis (use ':)' at most). 4) Output ONLY the raw message text.`;

  const historyLine = Array.isArray(recentHistory) && recentHistory.length > 0
    ? `Recent chat:\n${recentHistory.slice(-4).join("\n")}\n`
    : "";
  const prompt =
    `${historyLine}Table state: ${gameContext || "Active turn"}\nEvent: ${eventType || "chat"}\n` +
    (userMessage ? `${playerName || "Player"} just wrote: "${userMessage}"\nReply directly to them.` : "Make one short natural table remark reacting to the event.");

  try {
    const raw = await callGeminiInteractionsApi(
      {
        model: GEMINI_MODEL,
        system_instruction: systemInstruction,
        input: prompt,
        store: false,
        generation_config: { max_output_tokens: 56 },
      },
      apiKey,
      3500
    );
    const cleaned = sanitizeAscii(raw.replace(/^["']|["']$/g, ""), 90);
    if (cleaned.length >= 2) {
      return { message: cleaned, source: "gemini" };
    }
  } catch (_) {}

  return { message: fallback, source: "persona" };
}

const COLORS = ["Red", "Yellow", "Green", "Blue"];

function sanitizeAscii(text, maxLen = 120) {
  if (typeof text !== "string") return "";
  return text.replace(/[^\x20-\x7E]/g, "").trim().slice(0, maxLen);
}

function generateStandardDeck(playerCount) {
  const deckCount = Math.max(1, Math.ceil((Math.max(2, playerCount) * 8 + 24) / 108));
  const cards = [];
  let uid = 1;

  for (let d = 0; d < deckCount; d++) {
    for (let c = 0; c < 4; c++) {
      const colName = COLORS[c];
      cards.push({ id: `card_${uid++}_${colName}_0`, c, t: 0, n: 0, p: 0 });
      for (let num = 1; num <= 9; num++) {
        cards.push({ id: `card_${uid++}_${colName}_${num}_a`, c, t: 0, n: num, p: num });
        cards.push({ id: `card_${uid++}_${colName}_${num}_b`, c, t: 0, n: num, p: num });
      }
      cards.push({ id: `card_${uid++}_${colName}_skip_a`, c, t: 1, n: -1, p: 20 });
      cards.push({ id: `card_${uid++}_${colName}_skip_b`, c, t: 1, n: -1, p: 20 });
      cards.push({ id: `card_${uid++}_${colName}_rev_a`, c, t: 2, n: -1, p: 20 });
      cards.push({ id: `card_${uid++}_${colName}_rev_b`, c, t: 2, n: -1, p: 20 });
      cards.push({ id: `card_${uid++}_${colName}_draw2_a`, c, t: 3, n: -1, p: 20 });
      cards.push({ id: `card_${uid++}_${colName}_draw2_b`, c, t: 3, n: -1, p: 20 });
    }
    for (let i = 1; i <= 4; i++) {
      cards.push({ id: `card_${uid++}_wild_${i}`, c: 4, t: 4, n: -1, p: 50 });
    }
    for (let i = 1; i <= 4; i++) {
      cards.push({ id: `card_${uid++}_wild4_${i}`, c: 4, t: 5, n: -1, p: 50 });
    }
  }
  return cards;
}

function shuffleInPlace(arr) {
  for (let i = arr.length - 1; i > 0; i--) {
    const k = crypto.randomInt(i + 1);
    const tmp = arr[i];
    arr[i] = arr[k];
    arr[k] = tmp;
  }
  return arr;
}

function canPlayCard(card, topDiscard, activeColor) {
  if (!card || !topDiscard) return false;
  if (card.t === 4 || card.t === 5) return true; // Wild / WildDrawFour
  if (card.c === activeColor) return true;
  if (card.t === 0 && topDiscard.t === 0 && card.n === topDiscard.n) return true;
  if (card.t !== 0 && card.t === topDiscard.t) return true;
  return false;
}

function buildWsFrame(opcode, payloadBuffer) {
  const len = payloadBuffer.length;
  let header;
  if (len < 126) {
    header = Buffer.allocUnsafe(2);
    header[0] = 0x80 | (opcode & 0x0f);
    header[1] = len;
  } else if (len < 65536) {
    header = Buffer.allocUnsafe(4);
    header[0] = 0x80 | (opcode & 0x0f);
    header[1] = 126;
    header.writeUInt16BE(len, 2);
  } else {
    header = Buffer.allocUnsafe(10);
    header[0] = 0x80 | (opcode & 0x0f);
    header[1] = 127;
    header.writeBigUInt64BE(BigInt(len), 2);
  }
  return Buffer.concat([header, payloadBuffer]);
}

function createFliporaServer(options = {}) {
  const startTime = Date.now();
  const quiet = Boolean(options.quiet);
  const clients = new Map(); // clientId -> client
  const queues = new Map(); // queueKey -> [client, ...]
  const rooms = new Map(); // roomId (e.g. FLP-1234) -> room
  let clientCounter = 1;
  let matchCounter = 1;

  function log(...args) {
    if (!quiet) console.log("[FliporaServer]", ...args);
  }

  function sendRawFrame(client, opcode, buf) {
    if (!client || client.closed || !client.socket || client.socket.destroyed) return;
    try {
      client.socket.write(buildWsFrame(opcode, buf));
    } catch (_) {
      cleanupClient(client);
    }
  }

  function sendJson(client, obj) {
    if (!client || client.closed) return;
    const json = JSON.stringify(obj);
    sendRawFrame(client, 0x01, Buffer.from(json, "utf8"));
  }

  function broadcastOnlineStats() {
    const queuedCount = Array.from(queues.values()).reduce((sum, q) => sum + q.length, 0);
    const payload = {
      type: "online_stats",
      onlinePlayers: clients.size,
      queuedPlayers: queuedCount,
      activeRooms: rooms.size,
    };
    for (const c of clients.values()) {
      sendJson(c, payload);
    }
  }

  function sendRoomLobbyState(room) {
    if (!room) return;
    for (const member of room.members) {
      if (member.isBot) continue;
      const client = clients.get(member.clientId);
      if (!client) continue;
      sendJson(client, {
        type: "room_state",
        code: room.code,
        mode: room.mode,
        status: room.status,
        hostClientId: room.hostClientId,
        isHost: room.hostClientId === member.clientId,
        yourSeatIndex: member.seatIndex,
        maxPlayers: room.maxPlayers,
        isTeamMode: room.isTeamMode,
        entryCoins: room.entryCoins,
        tableTheme: room.tableTheme,
        onlinePlayers: clients.size,
        members: room.members.map((m) => ({
          clientId: m.clientId,
          seatIndex: m.seatIndex,
          name: m.name,
          avatarIndex: m.avatarIndex,
          coins: m.coins,
          level: m.level,
          isHost: m.clientId === room.hostClientId,
          isBot: Boolean(m.isBot),
        })),
      });
    }
  }

  function drawFromMatchDeck(match) {
    if (match.drawPile.length === 0 && match.discardPile.length > 1) {
      const top = match.discardPile.pop();
      const recycled = match.discardPile.splice(0, match.discardPile.length);
      match.discardPile.push(top);
      shuffleInPlace(recycled);
      match.drawPile.push(...recycled);
    }
    if (match.drawPile.length === 0) return null;
    return match.drawPile.pop();
  }

  function clearMatchTimers(room) {
    if (!room || !room.match) return;
    if (room.match.turnTimer) {
      clearTimeout(room.match.turnTimer);
      room.match.turnTimer = null;
    }
    if (room.match.botTimer) {
      clearTimeout(room.match.botTimer);
      room.match.botTimer = null;
    }
  }

  function broadcastToRoomClients(room, objBuilder) {
    for (const seat of room.members) {
      if (seat.isBot || seat.disconnected) continue;
      const c = clients.get(seat.clientId);
      if (!c) continue;
      const payload = typeof objBuilder === "function" ? objBuilder(seat, c) : objBuilder;
      sendJson(c, payload);
    }
  }

  function scheduleTurnAndBots(room) {
    const match = room.match;
    if (!match || match.status !== "playing") return;
    clearMatchTimers(room);

    if (match.seats[match.currentTurnSeat] && match.seats[match.currentTurnSeat].finishRank > 0) {
      advanceTurnIndex(match, 1);
    }

    const activeSeat = match.seats[match.currentTurnSeat];
    if (!activeSeat || activeSeat.finishRank > 0) return;

    match.turnTimer = setTimeout(() => {
      if (!room.match || room.match.status !== "playing") return;
      handleTurnTimeout(room, activeSeat.seatIndex);
    }, TURN_SECONDS * 1000 + TURN_GRACE_MS);

    if (activeSeat.isBot) {
      const anyActiveHumans = match.seats.some((s) => !s.isBot && !s.finishRank && !s.disconnected);
      // Human-like variable thinking cadence while players are active; fast resolution once spectators remain
      const botDelayMs = anyActiveHumans ? (900 + crypto.randomInt(1500)) : 380;
      match.botTimer = setTimeout(() => {
        if (!room.match || room.match.status !== "playing") return;
        executeBotTurn(room, activeSeat.seatIndex);
      }, botDelayMs);
    }
  }

  function initializeAndStartMatch(room) {
    clearMatchTimers(room);
    room.status = "playing";

    const seats = room.members.map((m, idx) => {
      m.seatIndex = idx;
      return {
        seatIndex: idx,
        clientId: m.clientId,
        name: m.name,
        avatarIndex: m.avatarIndex,
        coins: m.coins || 0,
        level: m.level || 1,
        isBot: Boolean(m.isBot),
        disconnected: false,
        hand: [],
        unoDeclared: false,
        isVulnerableToChallenge: false,
        finishRank: 0,
      };
    });

    const drawPile = shuffleInPlace(generateStandardDeck(seats.length));
    for (let s = 0; s < seats.length; s++) {
      for (let k = 0; k < 7; k++) {
        if (drawPile.length > 0) seats[s].hand.push(drawPile.pop());
      }
    }

    let firstDiscard = null;
    while (drawPile.length > 0) {
      const candidate = drawPile.pop();
      if (candidate.t === 5) {
        drawPile.unshift(candidate);
        shuffleInPlace(drawPile);
      } else {
        firstDiscard = candidate;
        break;
      }
    }
    const discardPile = firstDiscard ? [firstDiscard] : [];
    const activeColor = firstDiscard && firstDiscard.c !== 4 ? firstDiscard.c : 0;

    // Start first turn cleanly on a seat (Seat 0 for deterministic fairness)
    const startingSeat = 0;

    room.match = {
      seq: 1,
      status: "playing",
      seats,
      drawPile,
      discardPile,
      topDiscard: firstDiscard,
      activeColor,
      currentTurnSeat: startingSeat,
      isClockwise: true,
      hasDrawnThisTurn: false,
      drawnCardId: null,
      winnerSeat: -1,
      nextFinishRank: 1,
      rematchVotes: new Set(),
      turnTimer: null,
      botTimer: null,
    };

    broadcastToRoomClients(room, (seat) => ({
      type: "match_start",
      roomId: room.code,
      mode: room.mode,
      city: room.city || "PRIVATE",
      entryCoins: room.entryCoins || 0,
      isTeamMode: Boolean(room.isTeamMode),
      tableTheme: room.tableTheme || "Auto",
      yourSeatIndex: seat.seatIndex,
      yourClientId: seat.clientId,
      currentTurnSeat: room.match.currentTurnSeat,
      isClockwise: room.match.isClockwise,
      activeColor: room.match.activeColor,
      topDiscard: room.match.topDiscard,
      drawPileCount: room.match.drawPile.length,
      seats: room.match.seats.map((s) => ({
        seatIndex: s.seatIndex,
        clientId: s.clientId,
        name: s.name,
        avatarIndex: s.avatarIndex,
        coins: s.coins,
        level: s.level,
        isBot: s.isBot,
        hand: s.hand,
      })),
    }));

    scheduleTurnAndBots(room);
    broadcastOnlineStats();
  }

  function getActiveSeatCount(match) {
    if (!match || !match.seats) return 0;
    let active = 0;
    for (const s of match.seats) {
      if (!s.finishRank) active++;
    }
    return active;
  }

  function peekNextTurnIndex(match, steps = 1) {
    const n = match.seats.length;
    if (n === 0 || getActiveSeatCount(match) <= 0) return match.currentTurnSeat;
    const dir = match.isClockwise ? 1 : -1;
    let idx = match.currentTurnSeat;
    let moved = 0;
    let guard = 0;
    const targetSteps = Math.max(1, steps);
    while (moved < targetSteps && guard++ < n * (targetSteps + 2)) {
      idx = (((idx + dir) % n) + n) % n;
      if (!match.seats[idx].finishRank) moved++;
    }
    return idx;
  }

  function advanceTurnIndex(match, steps = 1) {
    const next = peekNextTurnIndex(match, steps);
    match.currentTurnSeat = next;
    match.hasDrawnThisTurn = false;
    match.drawnCardId = null;
    // Expire un-challenged UNO vulnerability on non-current seats
    for (const s of match.seats) {
      if (s.seatIndex !== next && s.hand.length !== 1) {
        s.isVulnerableToChallenge = false;
      }
    }
    return next;
  }

  function buildCommonMatchEvent(room, kind, extra = {}) {
    const m = room.match;
    m.seq += 1;
    return {
      type: "match_event",
      kind,
      seq: m.seq,
      roomId: room.code,
      currentTurnSeat: m.currentTurnSeat,
      isClockwise: m.isClockwise,
      activeColor: m.activeColor,
      topDiscard: m.topDiscard,
      drawPileCount: m.drawPile.length,
      winnerSeat: m.winnerSeat,
      seatsCardCount: m.seats.map((s) => s.hand.length),
      seatsUno: m.seats.map((s) => Boolean(s.unoDeclared)),
      seatsVulnerable: m.seats.map((s) => Boolean(s.isVulnerableToChallenge)),
      seatsFinishRank: m.seats.map((s) => Number(s.finishRank || 0)),
      finishedSeat: extra.finishedSeat !== undefined ? extra.finishedSeat : -1,
      finishedRank: extra.finishedRank !== undefined ? extra.finishedRank : 0,
      ...extra,
    };
  }

  function executePlayCard(room, seatIndex, cardId, chosenColor, declareUnoFlag) {
    const match = room.match;
    if (!match || match.status !== "playing") return { ok: false, reason: "Match not active." };
    if (match.currentTurnSeat !== seatIndex) return { ok: false, reason: "Not your turn." };

    const player = match.seats[seatIndex];
    const cardIdx = player.hand.findIndex((c) => c.id === cardId);
    if (cardIdx < 0) return { ok: false, reason: "Card not in your hand." };

    const card = player.hand[cardIdx];
    if (!canPlayCard(card, match.topDiscard, match.activeColor)) {
      return { ok: false, reason: "Card does not match color, number, or symbol." };
    }

    const prevColor = match.activeColor;
    let finalColor = card.c === 4 ? (chosenColor >= 0 && chosenColor <= 3 ? chosenColor : 0) : card.c;

    player.hand.splice(cardIdx, 1);
    match.discardPile.push(card);
    match.topDiscard = card;

    if (player.hand.length === 1) {
      if (declareUnoFlag) {
        player.unoDeclared = true;
        player.isVulnerableToChallenge = false;
      } else {
        player.unoDeclared = false;
        player.isVulnerableToChallenge = true;
      }
    } else {
      player.unoDeclared = false;
      player.isVulnerableToChallenge = false;
    }

    let effectTargetSeat = -1;
    const penaltyCards = [];
    let effectDesc = "";

    switch (card.t) {
      case 0: // Number
        match.activeColor = finalColor;
        advanceTurnIndex(match, 1);
        effectDesc = `Played ${COLORS[card.c]} ${card.n}`;
        break;

      case 1: // Skip
        match.activeColor = finalColor;
        effectTargetSeat = peekNextTurnIndex(match, 1);
        advanceTurnIndex(match, 2);
        effectDesc = `${match.seats[effectTargetSeat].name} was SKIPPED!`;
        break;

      case 2: // Reverse
        match.activeColor = finalColor;
        if (getActiveSeatCount(match) <= 2) {
          advanceTurnIndex(match, 2);
          effectDesc = "REVERSE (2P Skip)! Go again!";
        } else {
          match.isClockwise = !match.isClockwise;
          advanceTurnIndex(match, 1);
          effectDesc = "REVERSE! Direction flipped!";
        }
        break;

      case 3: // DrawTwo
        match.activeColor = finalColor;
        effectTargetSeat = peekNextTurnIndex(match, 1);
        for (let i = 0; i < 2; i++) {
          const dc = drawFromMatchDeck(match);
          if (dc) {
            match.seats[effectTargetSeat].hand.push(dc);
            match.seats[effectTargetSeat].unoDeclared = false;
            match.seats[effectTargetSeat].isVulnerableToChallenge = false;
            penaltyCards.push(dc);
          }
        }
        advanceTurnIndex(match, 2);
        effectDesc = `${match.seats[effectTargetSeat].name} drew 2 and skipped!`;
        break;

      case 4: // Wild
        match.activeColor = finalColor;
        advanceTurnIndex(match, 1);
        effectDesc = `WILD! Color set to ${COLORS[finalColor]}.`;
        break;

      case 5: // WildDrawFour
        match.activeColor = finalColor;
        effectTargetSeat = peekNextTurnIndex(match, 1);
        for (let i = 0; i < 4; i++) {
          const dc = drawFromMatchDeck(match);
          if (dc) {
            match.seats[effectTargetSeat].hand.push(dc);
            match.seats[effectTargetSeat].unoDeclared = false;
            match.seats[effectTargetSeat].isVulnerableToChallenge = false;
            penaltyCards.push(dc);
          }
        }
        advanceTurnIndex(match, 2);
        effectDesc = `WILD +4 (${COLORS[finalColor]})! ${match.seats[effectTargetSeat].name} drew 4!`;
        break;
    }

    let finishedSeatThisMove = -1;
    let finishedRankThisMove = 0;
    if (player.hand.length === 0 && !player.finishRank) {
      player.finishRank = match.nextFinishRank++;
      player.unoDeclared = false;
      player.isVulnerableToChallenge = false;
      finishedSeatThisMove = seatIndex;
      finishedRankThisMove = player.finishRank;

      const activeSeats = match.seats.filter((s) => !s.finishRank);
      if (activeSeats.length <= 1) {
        if (activeSeats.length === 1) {
          activeSeats[0].finishRank = match.nextFinishRank++;
        }
        const rank1Seat = match.seats.find((s) => s.finishRank === 1) || player;
        match.status = "ended";
        match.winnerSeat = rank1Seat.seatIndex;
        room.status = "ended";
        clearMatchTimers(room);
        effectDesc = `${rank1Seat.name} WINS #1! Match complete!`;
      } else {
        effectDesc = `${player.name} FINISHED #${player.finishRank}! (${activeSeats.length} left)`;
        if (match.seats[match.currentTurnSeat] && match.seats[match.currentTurnSeat].finishRank > 0) {
          advanceTurnIndex(match, 1);
        }
      }
    }

    broadcastToRoomClients(room, () =>
      buildCommonMatchEvent(room, "card_played", {
        actorSeat: seatIndex,
        playedCard: card,
        chosenColor: finalColor,
        prevColor,
        effectTargetSeat,
        penaltyCards,
        declaredUno: Boolean(declareUnoFlag && player.hand.length === 1),
        finishedSeat: finishedSeatThisMove,
        finishedRank: finishedRankThisMove,
        effectDesc,
      })
    );

    if (match.status === "playing") {
      scheduleTurnAndBots(room);

      // Natural low-frequency bot banter inside mixed human+bot server rooms
      const now = Date.now();
      const lastBotChatAt = match.lastBotChatAt || 0;
      const anyHumans = match.seats.some((s) => !s.isBot && !s.disconnected);
      if (anyHumans && now - lastBotChatAt > 16000) {
        let reactBot = null;
        let reactType = null;
        if (player.isBot && (card.t === 3 || card.t === 5 || card.t === 1) && crypto.randomInt(3) === 0) {
          reactBot = player;
          reactType = "bot_attacked_human";
        } else if (!player.isBot && effectTargetSeat >= 0 && match.seats[effectTargetSeat] && match.seats[effectTargetSeat].isBot && crypto.randomInt(2) === 0) {
          reactBot = match.seats[effectTargetSeat];
          reactType = "human_attacked_bot";
        } else if (player.hand.length === 1 && player.isBot && crypto.randomInt(2) === 0) {
          reactBot = player;
          reactType = "uno";
        }

        if (reactBot) {
          match.lastBotChatAt = now;
          const humanSeat = match.seats.find((s) => !s.isBot) || match.seats[0];
          generateBotReply({
            botName: reactBot.name,
            playerName: humanSeat ? humanSeat.name : "Player",
            city: room.city,
            eventType: reactType,
            gameContext: effectDesc,
            userMessage: "",
            recentHistory: match.chatHistory || [],
          }).then((res) => {
            if (!room.match || room.match.status !== "playing") return;
            const entry = `${reactBot.name}: ${res.message}`;
            room.match.chatHistory = (room.match.chatHistory || []).slice(-6).concat([entry]);
            broadcastToRoomClients(room, () => ({
              type: "chat_message",
              roomId: room.code,
              seatIndex: reactBot.seatIndex,
              senderName: reactBot.name,
              message: res.message,
              timestamp: Date.now(),
            }));
          });
        }
      }
    }
    return { ok: true };
  }

  function executeDrawCard(room, seatIndex) {
    const match = room.match;
    if (!match || match.status !== "playing") return { ok: false, reason: "Match not active." };
    if (match.currentTurnSeat !== seatIndex) return { ok: false, reason: "Not your turn." };
    if (match.hasDrawnThisTurn) return { ok: false, reason: "Already drew a card this turn." };

    const player = match.seats[seatIndex];
    const drawn = drawFromMatchDeck(match);
    if (!drawn) {
      advanceTurnIndex(match, 1);
      broadcastToRoomClients(room, () =>
        buildCommonMatchEvent(room, "turn_passed", {
          actorSeat: seatIndex,
          effectDesc: `${player.name} passed (deck empty).`,
        })
      );
      scheduleTurnAndBots(room);
      return { ok: true };
    }

    player.hand.push(drawn);
    player.unoDeclared = false;
    player.isVulnerableToChallenge = false;

    const playableDrawn = canPlayCard(drawn, match.topDiscard, match.activeColor);
    let turnAdvanced = false;
    if (playableDrawn) {
      match.hasDrawnThisTurn = true;
      match.drawnCardId = drawn.id;
    } else {
      advanceTurnIndex(match, 1);
      turnAdvanced = true;
    }

    broadcastToRoomClients(room, () =>
      buildCommonMatchEvent(room, "card_drawn", {
        actorSeat: seatIndex,
        drawnCard: drawn,
        canPlayDrawn: playableDrawn,
        turnAdvanced,
        effectDesc: `${player.name} drew a card${turnAdvanced ? "" : " (playable)"}.`,
      })
    );

    scheduleTurnAndBots(room);
    return { ok: true };
  }

  function executePassTurn(room, seatIndex) {
    const match = room.match;
    if (!match || match.status !== "playing") return { ok: false, reason: "Match not active." };
    if (match.currentTurnSeat !== seatIndex) return { ok: false, reason: "Not your turn." };
    if (!match.hasDrawnThisTurn) return { ok: false, reason: "Must draw before passing." };

    const player = match.seats[seatIndex];
    advanceTurnIndex(match, 1);
    broadcastToRoomClients(room, () =>
      buildCommonMatchEvent(room, "turn_passed", {
        actorSeat: seatIndex,
        effectDesc: `${player.name} kept card and passed.`,
      })
    );
    scheduleTurnAndBots(room);
    return { ok: true };
  }

  function executeDeclareUno(room, seatIndex) {
    const match = room.match;
    if (!match || match.status !== "playing") return { ok: false, reason: "Match not active." };
    const player = match.seats[seatIndex];
    if (!player) return { ok: false, reason: "Invalid seat." };
    if (player.hand.length > 2) return { ok: false, reason: "Can only call FLIP/UNO with 1 or 2 cards." };
    player.unoDeclared = true;
    player.isVulnerableToChallenge = false;

    broadcastToRoomClients(room, () =>
      buildCommonMatchEvent(room, "uno_declared", {
        actorSeat: seatIndex,
        effectDesc: `${player.name} called FLIP!`,
      })
    );
    return { ok: true };
  }

  function executeChallengeUno(room, challengerSeat, targetSeat) {
    const match = room.match;
    if (!match || match.status !== "playing") return { ok: false, reason: "Match not active." };
    const target = match.seats[targetSeat];
    const challenger = match.seats[challengerSeat];
    if (!target || !challenger || targetSeat === challengerSeat) {
      return { ok: false, reason: "Invalid challenge target." };
    }
    if (target.finishRank > 0 || target.hand.length !== 1 || target.unoDeclared || !target.isVulnerableToChallenge) {
      return { ok: false, reason: `${target.name} is safe from UNO challenge.` };
    }

    const penaltyCards = [];
    for (let i = 0; i < 2; i++) {
      const dc = drawFromMatchDeck(match);
      if (dc) {
        target.hand.push(dc);
        penaltyCards.push(dc);
      }
    }
    target.unoDeclared = false;
    target.isVulnerableToChallenge = false;

    broadcastToRoomClients(room, () =>
      buildCommonMatchEvent(room, "uno_challenged", {
        actorSeat: challengerSeat,
        effectTargetSeat: targetSeat,
        penaltyCards,
        effectDesc: `${challenger.name} caught ${target.name} (+2 penalty)!`,
      })
    );
    return { ok: true };
  }

  function handleTurnTimeout(room, timedOutSeat) {
    const match = room.match;
    if (!match || match.status !== "playing" || match.currentTurnSeat !== timedOutSeat) return;

    const player = match.seats[timedOutSeat];
    if (match.hasDrawnThisTurn) {
      executePassTurn(room, timedOutSeat);
      return;
    }

    const drawn = drawFromMatchDeck(match);
    if (drawn) {
      player.hand.push(drawn);
      player.unoDeclared = false;
      player.isVulnerableToChallenge = false;
    }
    advanceTurnIndex(match, 1);

    broadcastToRoomClients(room, () =>
      buildCommonMatchEvent(room, "turn_timeout", {
        actorSeat: timedOutSeat,
        drawnCard: drawn,
        effectDesc: `${player.name} timed out — auto-drew 1 & passed.`,
      })
    );
    scheduleTurnAndBots(room);
  }

  function pickBestColorForHand(hand) {
    const counts = [0, 0, 0, 0];
    for (const c of hand) {
      if (c.c >= 0 && c.c <= 3) counts[c.c]++;
    }
    let best = 0;
    for (let i = 1; i < 4; i++) {
      if (counts[i] > counts[best]) best = i;
    }
    return best;
  }

  function executeBotTurn(room, seatIndex) {
    const match = room.match;
    if (!match || match.status !== "playing" || match.currentTurnSeat !== seatIndex) return;
    const bot = match.seats[seatIndex];
    const playable = bot.hand.filter((c) => canPlayCard(c, match.topDiscard, match.activeColor));
    if (playable.length > 0) {
      // Prefer non-wild first, then highest point value
      playable.sort((a, b) => {
        const aw = a.c === 4 ? 1 : 0;
        const bw = b.c === 4 ? 1 : 0;
        if (aw !== bw) return aw - bw;
        return b.p - a.p;
      });
      const chosen = playable[0];
      const bestColor = chosen.c === 4 ? pickBestColorForHand(bot.hand) : chosen.c;
      const callUno = bot.hand.length === 2;
      executePlayCard(room, seatIndex, chosen.id, bestColor, callUno);
      return;
    }

    if (!match.hasDrawnThisTurn) {
      executeDrawCard(room, seatIndex);
      if (match.status === "playing" && match.currentTurnSeat === seatIndex && match.hasDrawnThisTurn) {
        const dc = bot.hand.find((c) => c.id === match.drawnCardId);
        if (dc && canPlayCard(dc, match.topDiscard, match.activeColor)) {
          const bestColor = dc.c === 4 ? pickBestColorForHand(bot.hand) : dc.c;
          executePlayCard(room, seatIndex, dc.id, bestColor, bot.hand.length === 2);
        } else {
          executePassTurn(room, seatIndex);
        }
      }
    } else {
      executePassTurn(room, seatIndex);
    }
  }

  function removeClientFromQueue(client) {
    if (!client.queueKey) return;
    const q = queues.get(client.queueKey);
    if (q) {
      const idx = q.indexOf(client);
      if (idx >= 0) q.splice(idx, 1);
      if (q.length === 0) {
        queues.delete(client.queueKey);
      } else {
        for (const peer of q) {
          sendJson(peer, {
            type: "queue_update",
            queueKey: client.queueKey,
            queueSize: q.length,
            onlinePlayers: clients.size,
            players: q.map((p) => ({ name: p.name, avatarIndex: p.avatarIndex, level: p.level })),
          });
        }
      }
    }
    client.queueKey = null;
  }

  function removeClientFromRoom(client, reason = "left") {
    if (!client.roomId) return;
    const room = rooms.get(client.roomId);
    const oldRoomId = client.roomId;
    client.roomId = null;
    if (!room) return;

    if (room.status === "waiting") {
      room.members = room.members.filter((m) => m.clientId !== client.id);
      if (room.members.length === 0) {
        rooms.delete(oldRoomId);
      } else {
        if (room.hostClientId === client.id) {
          room.hostClientId = room.members[0].clientId;
        }
        room.members.forEach((m, i) => (m.seatIndex = i));
        sendRoomLobbyState(room);
      }
      broadcastOnlineStats();
      return;
    }

    if (room.match && (room.status === "playing" || room.status === "ended")) {
      const seat = room.match.seats.find((s) => s.clientId === client.id);
      if (seat) {
        seat.disconnected = true;
        seat.isBot = true;
      }

      const activeHumans = room.match.seats.filter((s) => !s.isBot && !s.disconnected).length;
      if (activeHumans === 0) {
        clearMatchTimers(room);
        rooms.delete(oldRoomId);
      } else if (room.status === "playing") {
        broadcastToRoomClients(room, () =>
          buildCommonMatchEvent(room, "player_left", {
            actorSeat: seat ? seat.seatIndex : -1,
            reason,
            effectDesc: seat ? `${seat.name} disconnected.` : "A player left.",
          })
        );
        scheduleTurnAndBots(room);
      }
      broadcastOnlineStats();
    }
  }

  function cleanupClient(client) {
    if (!client || client.closed) return;
    client.closed = true;
    removeClientFromQueue(client);
    removeClientFromRoom(client, "disconnected");
    clients.delete(client.id);
    try {
      if (!client.socket.destroyed) client.socket.destroy();
    } catch (_) {}
    broadcastOnlineStats();
  }

  function buildQueueRoomAndStart(matchedClients, mode, city, entryCoins, isTeamMode, targetPlayers, fillWithBots) {
    const code = `MCH-${String(matchCounter++).padStart(4, "0")}`;
    const usedNames = new Set(matchedClients.map((c) => c.name.toLowerCase()));
    const members = matchedClients.map((c, idx) => ({
      clientId: c.id,
      seatIndex: idx,
      name: c.name,
      avatarIndex: c.avatarIndex,
      coins: c.coins,
      level: c.level,
      isBot: false,
    }));

    if (fillWithBots) {
      const botStart = crypto.randomInt(BOT_PROFILES.length);
      let checked = 0;
      while (members.length < targetPlayers && checked < BOT_PROFILES.length * 2) {
        const bp = BOT_PROFILES[(botStart + checked) % BOT_PROFILES.length];
        checked++;
        let botName = bp.name;
        if (usedNames.has(botName.toLowerCase())) {
          if (checked <= BOT_PROFILES.length) continue;
          botName = `${bp.name} ${checked}`;
        }
        usedNames.add(botName.toLowerCase());
        members.push({
          clientId: `bot_${members.length}`,
          seatIndex: members.length,
          name: botName,
          avatarIndex: bp.avatarIndex,
          coins: 4500 + crypto.randomInt(28000),
          level: 9 + crypto.randomInt(13),
          isBot: true,
        });
      }
    }

    const room = {
      code,
      mode,
      city,
      entryCoins,
      isTeamMode: Boolean(isTeamMode),
      maxPlayers: members.length,
      tableTheme: "Auto",
      hostClientId: matchedClients[0].id,
      status: "playing",
      members,
      match: null,
    };
    rooms.set(code, room);

    for (let i = 0; i < matchedClients.length; i++) {
      const c = matchedClients[i];
      c.queueKey = null;
      c.roomId = code;
      c.seatIndex = i;
      sendJson(c, {
        type: "match_found",
        roomId: code,
        mode,
        city,
        entryCoins,
        yourSeatIndex: i,
        opponents: members
          .filter((m) => m.seatIndex !== i)
          .map((m) => ({
            seatIndex: m.seatIndex,
            name: m.name,
            avatarIndex: m.avatarIndex,
            isBot: m.isBot,
            coins: m.coins,
            level: m.level,
          })),
      });
    }

    initializeAndStartMatch(room);
  }

  function handleClientMessage(client, msg) {
    if (!msg || typeof msg.type !== "string") return;

    switch (msg.type) {
      case "ping":
        sendJson(client, { type: "pong", ts: Date.now(), onlinePlayers: clients.size });
        return;

      case "hello": {
        const cleanName = sanitizeAscii(msg.name, 24);
        if (cleanName) client.name = cleanName;
        if (Number.isInteger(msg.avatarIndex)) client.avatarIndex = Math.max(0, Math.min(20, msg.avatarIndex));
        if (typeof msg.coins === "number" && msg.coins >= 0) client.coins = Math.floor(msg.coins);
        if (typeof msg.level === "number" && msg.level >= 1) client.level = Math.floor(msg.level);
        sendJson(client, {
          type: "hello_ack",
          clientId: client.id,
          name: client.name,
          avatarIndex: client.avatarIndex,
          onlinePlayers: clients.size,
        });
        broadcastOnlineStats();
        return;
      }

      case "get_stats":
        sendJson(client, {
          type: "online_stats",
          onlinePlayers: clients.size,
          queuedPlayers: Array.from(queues.values()).reduce((s, q) => s + q.length, 0),
          activeRooms: rooms.size,
        });
        return;

      case "queue_join": {
        removeClientFromQueue(client);
        removeClientFromRoom(client, "requeue");

        const mode = sanitizeAscii(msg.mode || "Duel1v1", 24) || "Duel1v1";
        const city = sanitizeAscii(msg.city || "NEW DELHI", 32) || "NEW DELHI";
        const entryCoins = Math.max(0, parseInt(msg.entryCoins || 0, 10) || 0);
        const targetPlayers = Math.max(2, Math.min(10, parseInt(msg.targetPlayers || (mode === "Duel1v1" ? 2 : 4), 10) || 2));
        const isTeamMode = mode === "Team2v2";

        // QuickMatch pairs players regardless of city; specific city queues match same mode + city + entryCoins
        const qKey = mode === "QuickMatch"
          ? `QuickMatch||0|${targetPlayers}`
          : `${mode}|${city}|${entryCoins}|${targetPlayers}`;

        let q = queues.get(qKey);
        if (!q) {
          q = [];
          queues.set(qKey, q);
        }
        client.queueKey = qKey;
        client.queueMeta = { mode, city, entryCoins, isTeamMode, targetPlayers };
        q.push(client);

        sendJson(client, {
          type: "queue_joined",
          queueKey: qKey,
          mode,
          city,
          entryCoins,
          queueSize: q.length,
          targetPlayers,
          onlinePlayers: clients.size,
        });

        for (const peer of q) {
          sendJson(peer, {
            type: "queue_update",
            queueKey: qKey,
            queueSize: q.length,
            targetPlayers,
            onlinePlayers: clients.size,
            players: q.map((p) => ({ name: p.name, avatarIndex: p.avatarIndex, level: p.level })),
          });
        }

        if (q.length >= targetPlayers) {
          const matched = q.splice(0, targetPlayers);
          if (q.length === 0) queues.delete(qKey);
          buildQueueRoomAndStart(matched, mode, city, entryCoins, isTeamMode, targetPlayers, false);
        }
        broadcastOnlineStats();
        return;
      }

      case "queue_leave":
        removeClientFromQueue(client);
        sendJson(client, { type: "queue_left", onlinePlayers: clients.size });
        broadcastOnlineStats();
        return;

      case "queue_fill_bots": {
        if (!client.queueKey) {
          sendJson(client, { type: "error", message: "Not currently in a queue." });
          return;
        }
        const q = queues.get(client.queueKey);
        if (!q || q.length === 0) return;
        const meta = client.queueMeta || { mode: "Duel1v1", city: "NEW DELHI", entryCoins: 0, isTeamMode: false, targetPlayers: 2 };
        const matched = q.splice(0, meta.targetPlayers);
        if (q.length === 0) queues.delete(client.queueKey);
        buildQueueRoomAndStart(matched, meta.mode, meta.city, meta.entryCoins, meta.isTeamMode, meta.targetPlayers, true);
        broadcastOnlineStats();
        return;
      }

      case "create_room": {
        removeClientFromQueue(client);
        removeClientFromRoom(client, "create_new_room");

        let code = sanitizeAscii(msg.code || "", 16).toUpperCase();
        if (!code) code = `FLP-${crypto.randomInt(1000, 9999)}`;
        if (rooms.has(code)) {
          sendJson(client, { type: "room_error", message: `Room ${code} already exists. Tap NEW or use JOIN CODE.` });
          return;
        }

        const maxPlayers = Math.max(2, Math.min(20, parseInt(msg.maxPlayers || 4, 10) || 4));
        const isTeamMode = Boolean(msg.isTeamMode && maxPlayers >= 4 && maxPlayers % 2 === 0);
        const entryCoins = Math.max(0, parseInt(msg.entryCoins || 0, 10) || 0);
        const tableTheme = sanitizeAscii(msg.tableTheme || "Auto", 32) || "Auto";

        const room = {
          code,
          mode: isTeamMode ? "Team2v2" : "PrivateRoom",
          city: `Private ${code}`,
          hostClientId: client.id,
          status: "waiting",
          maxPlayers,
          isTeamMode,
          entryCoins,
          tableTheme,
          members: [
            {
              clientId: client.id,
              seatIndex: 0,
              name: client.name,
              avatarIndex: client.avatarIndex,
              coins: client.coins,
              level: client.level,
              isBot: false,
            },
          ],
          match: null,
        };
        rooms.set(code, room);
        client.roomId = code;
        client.seatIndex = 0;

        sendRoomLobbyState(room);
        broadcastOnlineStats();
        return;
      }

      case "join_room": {
        const code = sanitizeAscii(msg.code || "", 16).toUpperCase();
        if (!code) {
          sendJson(client, { type: "room_error", message: "Enter a room code to join." });
          return;
        }
        const room = rooms.get(code);
        if (!room) {
          sendJson(client, { type: "room_error", message: `No live room found with code ${code}.` });
          return;
        }
        if (room.status !== "waiting") {
          sendJson(client, { type: "room_error", message: `Room ${code} has already started.` });
          return;
        }
        if (room.members.some((m) => m.clientId === client.id)) {
          sendRoomLobbyState(room);
          return;
        }
        if (room.members.length >= room.maxPlayers) {
          sendJson(client, { type: "room_error", message: `Room ${code} is full (${room.maxPlayers}/${room.maxPlayers}).` });
          return;
        }

        removeClientFromQueue(client);
        removeClientFromRoom(client, "join_another_room");

        const seatIndex = room.members.length;
        room.members.push({
          clientId: client.id,
          seatIndex,
          name: client.name,
          avatarIndex: client.avatarIndex,
          coins: client.coins,
          level: client.level,
          isBot: false,
        });
        client.roomId = code;
        client.seatIndex = seatIndex;

        sendRoomLobbyState(room);
        broadcastOnlineStats();
        return;
      }

      case "update_room": {
        if (!client.roomId) return;
        const room = rooms.get(client.roomId);
        if (!room || room.status !== "waiting" || room.hostClientId !== client.id) return;
        if (msg.maxPlayers !== undefined) {
          room.maxPlayers = Math.max(room.members.length, Math.max(2, Math.min(20, parseInt(msg.maxPlayers, 10) || room.maxPlayers)));
        }
        if (msg.isTeamMode !== undefined) {
          room.isTeamMode = Boolean(msg.isTeamMode && room.maxPlayers >= 4 && room.maxPlayers % 2 === 0);
          room.mode = room.isTeamMode ? "Team2v2" : "PrivateRoom";
        }
        if (msg.entryCoins !== undefined) room.entryCoins = Math.max(0, parseInt(msg.entryCoins, 10) || 0);
        if (msg.tableTheme !== undefined) room.tableTheme = sanitizeAscii(msg.tableTheme, 32) || "Auto";
        sendRoomLobbyState(room);
        return;
      }

      case "start_room": {
        if (!client.roomId) {
          sendJson(client, { type: "room_error", message: "You are not inside a room." });
          return;
        }
        const room = rooms.get(client.roomId);
        if (!room || room.status !== "waiting") return;
        if (room.hostClientId !== client.id) {
          sendJson(client, { type: "room_error", message: "Only the room host can start the match." });
          return;
        }

        const fillBots = Boolean(msg.fillBots);
        if (room.members.length < 2 && !fillBots) {
          sendJson(client, {
            type: "room_error",
            message: "Waiting for more players to join (or tap Start Match to fill open seats).",
          });
          return;
        }

        if (fillBots && room.members.length < room.maxPlayers) {
          const used = new Set(room.members.map((m) => m.name.toLowerCase()));
          const botStart = crypto.randomInt(BOT_PROFILES.length);
          let botIdx = 0;
          while (room.members.length < room.maxPlayers) {
            const bp = BOT_PROFILES[(botStart + botIdx) % BOT_PROFILES.length];
            botIdx++;
            let name = bp.name;
            if (used.has(name.toLowerCase())) name = `${bp.name} ${botIdx}`;
            used.add(name.toLowerCase());
            room.members.push({
              clientId: `bot_${room.members.length}`,
              seatIndex: room.members.length,
              name,
              avatarIndex: bp.avatarIndex,
              coins: 4500 + crypto.randomInt(28000),
              level: 9 + crypto.randomInt(13),
              isBot: true,
            });
          }
        }

        initializeAndStartMatch(room);
        return;
      }

      case "leave_room":
        removeClientFromRoom(client, "leave_room");
        sendJson(client, { type: "room_left" });
        return;

      case "move_play": {
        const room = rooms.get(msg.roomId || client.roomId);
        if (!room || !room.match) return;
        const seat = room.match.seats.find((s) => s.clientId === client.id);
        if (!seat) return;
        const res = executePlayCard(room, seat.seatIndex, msg.cardId, parseInt(msg.chosenColor, 10), Boolean(msg.declareUno));
        if (!res.ok) sendJson(client, { type: "move_rejected", reason: res.reason });
        return;
      }

      case "move_draw": {
        const room = rooms.get(msg.roomId || client.roomId);
        if (!room || !room.match) return;
        const seat = room.match.seats.find((s) => s.clientId === client.id);
        if (!seat) return;
        const res = executeDrawCard(room, seat.seatIndex);
        if (!res.ok) sendJson(client, { type: "move_rejected", reason: res.reason });
        return;
      }

      case "move_pass": {
        const room = rooms.get(msg.roomId || client.roomId);
        if (!room || !room.match) return;
        const seat = room.match.seats.find((s) => s.clientId === client.id);
        if (!seat) return;
        const res = executePassTurn(room, seat.seatIndex);
        if (!res.ok) sendJson(client, { type: "move_rejected", reason: res.reason });
        return;
      }

      case "declare_uno": {
        const room = rooms.get(msg.roomId || client.roomId);
        if (!room || !room.match) return;
        const seat = room.match.seats.find((s) => s.clientId === client.id);
        if (!seat) return;
        const res = executeDeclareUno(room, seat.seatIndex);
        if (!res.ok) sendJson(client, { type: "move_rejected", reason: res.reason });
        return;
      }

      case "challenge_uno": {
        const room = rooms.get(msg.roomId || client.roomId);
        if (!room || !room.match) return;
        const seat = room.match.seats.find((s) => s.clientId === client.id);
        if (!seat) return;
        const res = executeChallengeUno(room, seat.seatIndex, parseInt(msg.targetSeat, 10));
        if (!res.ok) sendJson(client, { type: "move_rejected", reason: res.reason });
        return;
      }

      case "chat": {
        const room = rooms.get(msg.roomId || client.roomId);
        if (!room) {
          sendJson(client, { type: "error", message: "Chat requires being inside a live room or match." });
          return;
        }
        const text = sanitizeAscii(msg.message, 120);
        if (!text) return;

        let seatIndex = 0;
        let senderName = client.name;
        let senderIsBot = false;
        if (room.match && room.match.seats) {
          const s = room.match.seats.find((x) => x.clientId === client.id);
          if (s) {
            seatIndex = s.seatIndex;
            senderName = s.name;
            senderIsBot = Boolean(s.isBot);
          }
          room.match.chatHistory = (room.match.chatHistory || []).slice(-6).concat([`${senderName}: ${text}`]);
        } else {
          const m = room.members.find((x) => x.clientId === client.id);
          if (m) seatIndex = m.seatIndex;
        }

        broadcastToRoomClients(room, () => ({
          type: "chat_message",
          roomId: room.code,
          seatIndex,
          senderName,
          message: text,
          timestamp: Date.now(),
        }));

        // If this match has AI bot seat(s), let one bot reply naturally to the human message
        if (!senderIsBot && room.match && room.match.status === "playing") {
          const bots = room.match.seats.filter((s) => s.isBot);
          if (bots.length > 0) {
            const bot = bots[crypto.randomInt(bots.length)];
            const activeCol = COLORS[room.match.activeColor] || "Red";
            const gameCtx = `Active color: ${activeCol}, ${bot.name} cards: ${bot.hand.length}, ${senderName} cards: ${room.match.seats[seatIndex]?.hand?.length ?? "?"}`;
            const histSnap = (room.match.chatHistory || []).slice(-6);
            setTimeout(async () => {
              if (!room.match || room.match.status !== "playing") return;
              const res = await generateBotReply({
                botName: bot.name,
                playerName: senderName,
                city: room.city,
                eventType: "user_chat",
                gameContext: gameCtx,
                userMessage: text,
                recentHistory: histSnap,
              });
              if (!room.match || room.match.status !== "playing") return;
              room.match.lastBotChatAt = Date.now();
              room.match.chatHistory = (room.match.chatHistory || []).slice(-6).concat([`${bot.name}: ${res.message}`]);
              broadcastToRoomClients(room, () => ({
                type: "chat_message",
                roomId: room.code,
                seatIndex: bot.seatIndex,
                senderName: bot.name,
                message: res.message,
                timestamp: Date.now(),
              }));
            }, 950 + crypto.randomInt(600));
          }
        }
        return;
      }

      case "bot_chat_request": {
        const requestId = sanitizeAscii(msg.requestId || "", 40);
        const botName = sanitizeAscii(msg.botName || "Aanya", 24) || "Aanya";
        const playerName = sanitizeAscii(msg.playerName || client.name || "Player", 24) || "Player";
        const city = sanitizeAscii(msg.city || "Casual", 32) || "Casual";
        const eventType = sanitizeAscii(msg.eventType || "chat", 32) || "chat";
        const gameContext = sanitizeAscii(msg.gameContext || "", 160);
        const userMessage = sanitizeAscii(msg.userMessage || "", 120);
        const recentHistory = Array.isArray(msg.recentHistory)
          ? msg.recentHistory.slice(-6).map((l) => sanitizeAscii(String(l), 120)).filter(Boolean)
          : [];

        generateBotReply({
          botName,
          playerName,
          city,
          eventType,
          gameContext,
          userMessage,
          recentHistory,
        }).then((res) => {
          sendJson(client, {
            type: "bot_chat_reply",
            requestId,
            botName,
            message: res.message,
            source: res.source,
          });
        });
        return;
      }

      case "rematch": {
        const room = rooms.get(msg.roomId || client.roomId);
        if (!room || !room.match || room.match.status !== "ended") return;
        room.match.rematchVotes.add(client.id);
        const needed = room.match.seats.filter((s) => !s.isBot && !s.disconnected).length;
        broadcastToRoomClients(room, () => ({
          type: "rematch_status",
          roomId: room.code,
          votes: room.match.rematchVotes.size,
          needed,
        }));
        if (room.match.rematchVotes.size >= Math.max(1, needed)) {
          initializeAndStartMatch(room);
        }
        return;
      }
    }
  }

  function processSocketBuffer(client) {
    while (client.rxBuffer.length >= 2) {
      const byte1 = client.rxBuffer[0];
      const byte2 = client.rxBuffer[1];
      const fin = (byte1 & 0x80) !== 0;
      const opcode = byte1 & 0x0f;
      const masked = (byte2 & 0x80) !== 0;
      let payloadLen = byte2 & 0x7f;
      let offset = 2;

      if (payloadLen === 126) {
        if (client.rxBuffer.length < 4) return;
        payloadLen = client.rxBuffer.readUInt16BE(2);
        offset = 4;
      } else if (payloadLen === 127) {
        if (client.rxBuffer.length < 10) return;
        const bigLen = client.rxBuffer.readBigUInt64BE(2);
        if (bigLen > BigInt(MAX_FRAME_BYTES)) {
          cleanupClient(client);
          return;
        }
        payloadLen = Number(bigLen);
        offset = 10;
      }

      if (payloadLen > MAX_FRAME_BYTES) {
        cleanupClient(client);
        return;
      }

      const maskLen = masked ? 4 : 0;
      const totalFrameLen = offset + maskLen + payloadLen;
      if (client.rxBuffer.length < totalFrameLen) return;

      let maskKey = null;
      if (masked) {
        maskKey = client.rxBuffer.subarray(offset, offset + 4);
        offset += 4;
      }

      const payload = Buffer.allocUnsafe(payloadLen);
      client.rxBuffer.copy(payload, 0, offset, offset + payloadLen);
      client.rxBuffer = client.rxBuffer.subarray(totalFrameLen);

      if (masked && maskKey) {
        for (let i = 0; i < payloadLen; i++) {
          payload[i] ^= maskKey[i & 3];
        }
      }

      if (opcode === 0x08) {
        // Close frame
        sendRawFrame(client, 0x08, Buffer.alloc(0));
        cleanupClient(client);
        return;
      }
      if (opcode === 0x09) {
        // Ping -> Pong
        sendRawFrame(client, 0x0a, payload);
        continue;
      }
      if (opcode === 0x0a) {
        client.alive = true;
        continue;
      }

      if (opcode === 0x01 || opcode === 0x00) {
        client.fragmentBuffer = client.fragmentBuffer
          ? Buffer.concat([client.fragmentBuffer, payload])
          : payload;
        if (fin) {
          const text = client.fragmentBuffer.toString("utf8");
          client.fragmentBuffer = null;
          try {
            const msg = JSON.parse(text);
            handleClientMessage(client, msg);
          } catch (_) {
            sendJson(client, { type: "error", message: "Invalid JSON payload." });
          }
        }
      }
    }
  }

  const httpServer = http.createServer((req, res) => {
    const queuedCount = Array.from(queues.values()).reduce((sum, q) => sum + q.length, 0);
    if (req.url === "/" || req.url === "/health" || req.url === "/stats") {
      res.writeHead(200, {
        "Content-Type": "application/json",
        "Access-Control-Allow-Origin": "*",
      });
      res.end(
        JSON.stringify({
          ok: true,
          service: "flipora-online-server",
          version: "1.0.0",
          onlinePlayers: clients.size,
          queuedPlayers: queuedCount,
          activeRooms: rooms.size,
          geminiEnabled: Boolean(process.env.GEMINI_API_KEY),
          geminiModel: GEMINI_MODEL,
          uptimeSeconds: Math.floor((Date.now() - startTime) / 1000),
        })
      );
      return;
    }
    res.writeHead(404);
    res.end("Not found");
  });

  httpServer.on("upgrade", (req, socket, head) => {
    const upgradeHeader = (req.headers["upgrade"] || "").toLowerCase();
    const wsKey = req.headers["sec-websocket-key"];
    if (upgradeHeader !== "websocket" || !wsKey) {
      socket.write("HTTP/1.1 400 Bad Request\r\n\r\n");
      socket.destroy();
      return;
    }

    const acceptKey = crypto
      .createHash("sha1")
      .update(wsKey + WS_MAGIC_GUID)
      .digest("base64");

    const responseHeaders = [
      "HTTP/1.1 101 Switching Protocols",
      "Upgrade: websocket",
      "Connection: Upgrade",
      `Sec-WebSocket-Accept: ${acceptKey}`,
      "\r\n",
    ];
    socket.write(responseHeaders.join("\r\n"));
    socket.setNoDelay(true);

    const clientId = `c_${clientCounter++}`;
    const client = {
      id: clientId,
      socket,
      name: `Player_${clientCounter}`,
      avatarIndex: 0,
      coins: 5000,
      level: 1,
      queueKey: null,
      queueMeta: null,
      roomId: null,
      seatIndex: 0,
      rxBuffer: head && head.length ? Buffer.from(head) : Buffer.alloc(0),
      fragmentBuffer: null,
      alive: true,
      closed: false,
    };
    clients.set(clientId, client);

    socket.on("data", (chunk) => {
      client.alive = true;
      client.rxBuffer = client.rxBuffer.length > 0 ? Buffer.concat([client.rxBuffer, chunk]) : chunk;
      processSocketBuffer(client);
    });

    socket.on("close", () => cleanupClient(client));
    socket.on("end", () => cleanupClient(client));
    socket.on("error", () => cleanupClient(client));

    sendJson(client, {
      type: "welcome",
      clientId,
      onlinePlayers: clients.size,
      serverVersion: "1.0.0",
    });
    broadcastOnlineStats();
    if (client.rxBuffer.length > 0) processSocketBuffer(client);
  });

  const keepaliveInterval = setInterval(() => {
    for (const client of clients.values()) {
      if (!client.alive) {
        cleanupClient(client);
        continue;
      }
      client.alive = false;
      sendRawFrame(client, 0x09, Buffer.from("hb"));
    }
  }, 15000);

  return {
    httpServer,
    clients,
    rooms,
    queues,
    start(port = 8765, host = "0.0.0.0") {
      return new Promise((resolve) => {
        httpServer.listen(port, host, () => {
          const addr = httpServer.address();
          log(`Listening on ws://${host}:${addr.port} (HTTP health: http://${host}:${addr.port}/health)`);
          resolve(addr);
        });
      });
    },
    stop() {
      clearInterval(keepaliveInterval);
      for (const room of rooms.values()) clearMatchTimers(room);
      for (const client of Array.from(clients.values())) cleanupClient(client);
      return new Promise((resolve) => httpServer.close(resolve));
    },
  };
}

if (require.main === module) {
  const port = parseInt(process.env.PORT || "8765", 10);
  const host = process.env.HOST || "0.0.0.0";
  const server = createFliporaServer();
  server.start(port, host);
  process.on("SIGINT", async () => {
    console.log("\nShutting down FLIPORA server...");
    await server.stop();
    process.exit(0);
  });
}

module.exports = { createFliporaServer, canPlayCard, generateStandardDeck, extractTextFromGeminiInteraction };
