/**
 * End-to-End Integration Test for FLIPORA Online Multiplayer Server
 * Verifies:
 *  1. HTTP /health endpoint
 *  2. Two real WebSocket clients connecting + hello registration + online count broadcast
 *  3. Real 1v1 matchmaking queue pairing (Srajan vs Ananya), deck & hand sync, turn/card play, draw/pass, and live real-user chat
 *  4. Private Room create (FLP-9901), second real user joining, host starting, move rejection for out-of-turn cheat
 */

const assert = require("assert");
const crypto = require("crypto");
const http = require("http");
const net = require("net");
const { createFliporaServer, canPlayCard, extractTextFromGeminiInteraction } = require("./flipora_server");

class TestWsClient {
  constructor(port, host = "127.0.0.1") {
    this.port = port;
    this.host = host;
    this.socket = null;
    this.rxBuffer = Buffer.alloc(0);
    this.upgraded = false;
    this.queue = [];
    this.waiters = [];
  }

  connect() {
    return new Promise((resolve, reject) => {
      const key = crypto.randomBytes(16).toString("base64");
      const sock = net.createConnection(this.port, this.host, () => {
        const req = [
          "GET / HTTP/1.1",
          `Host: ${this.host}:${this.port}`,
          "Upgrade: websocket",
          "Connection: Upgrade",
          `Sec-WebSocket-Key: ${key}`,
          "Sec-WebSocket-Version: 13",
          "\r\n",
        ].join("\r\n");
        sock.write(req);
      });
      this.socket = sock;
      sock.on("error", reject);
      sock.on("data", (chunk) => {
        this.rxBuffer = Buffer.concat([this.rxBuffer, chunk]);
        if (!this.upgraded) {
          const idx = this.rxBuffer.indexOf("\r\n\r\n");
          if (idx < 0) return;
          const head = this.rxBuffer.subarray(0, idx).toString("utf8");
          assert(head.includes("101 Switching Protocols"), `Unexpected handshake: ${head}`);
          this.rxBuffer = this.rxBuffer.subarray(idx + 4);
          this.upgraded = true;
          resolve();
        }
        this._drainFrames();
      });
    });
  }

  _drainFrames() {
    while (this.rxBuffer.length >= 2) {
      const b1 = this.rxBuffer[0];
      const b2 = this.rxBuffer[1];
      const opcode = b1 & 0x0f;
      let len = b2 & 0x7f;
      let off = 2;
      if (len === 126) {
        if (this.rxBuffer.length < 4) return;
        len = this.rxBuffer.readUInt16BE(2);
        off = 4;
      } else if (len === 127) {
        if (this.rxBuffer.length < 10) return;
        len = Number(this.rxBuffer.readBigUInt64BE(2));
        off = 10;
      }
      if (this.rxBuffer.length < off + len) return;
      const payload = this.rxBuffer.subarray(off, off + len);
      this.rxBuffer = this.rxBuffer.subarray(off + len);
      if (opcode === 0x08) {
        this.socket.destroy();
        return;
      }
      if (opcode === 0x09) {
        this.sendRaw(0x0a, payload);
        continue;
      }
      if (opcode === 0x01) {
        const msg = JSON.parse(payload.toString("utf8"));
        const matchIdx = this.waiters.findIndex((w) => w.pred(msg));
        if (matchIdx >= 0) {
          const w = this.waiters.splice(matchIdx, 1)[0];
          clearTimeout(w.timer);
          w.resolve(msg);
        } else {
          this.queue.push(msg);
        }
      }
    }
  }

  sendRaw(opcode, buf) {
    const mask = crypto.randomBytes(4);
    const len = buf.length;
    let hdr;
    if (len < 126) {
      hdr = Buffer.allocUnsafe(6);
      hdr[0] = 0x80 | opcode;
      hdr[1] = 0x80 | len;
      mask.copy(hdr, 2);
    } else {
      hdr = Buffer.allocUnsafe(8);
      hdr[0] = 0x80 | opcode;
      hdr[1] = 0x80 | 126;
      hdr.writeUInt16BE(len, 2);
      mask.copy(hdr, 4);
    }
    const masked = Buffer.allocUnsafe(len);
    for (let i = 0; i < len; i++) masked[i] = buf[i] ^ mask[i & 3];
    this.socket.write(Buffer.concat([hdr, masked]));
  }

  send(obj) {
    this.sendRaw(0x01, Buffer.from(JSON.stringify(obj), "utf8"));
  }

  waitFor(pred, timeoutMs = 3000, label = "message") {
    const queuedIdx = this.queue.findIndex(pred);
    if (queuedIdx >= 0) {
      return Promise.resolve(this.queue.splice(queuedIdx, 1)[0]);
    }
    return new Promise((resolve, reject) => {
      const w = { pred, resolve, timer: null };
      w.timer = setTimeout(() => {
        const i = this.waiters.indexOf(w);
        if (i >= 0) this.waiters.splice(i, 1);
        reject(new Error(`Timeout waiting for ${label}`));
      }, timeoutMs);
      this.waiters.push(w);
    });
  }

  close() {
    if (this.socket && !this.socket.destroyed) this.socket.destroy();
  }
}

async function runTests() {
  const server = createFliporaServer({ quiet: true });
  const addr = await server.start(0, "127.0.0.1");
  const port = addr.port;
  console.log(`[E2E] Started test server on 127.0.0.1:${port}`);

  const c1 = new TestWsClient(port);
  const c2 = new TestWsClient(port);

  try {
    // 1. Verify /health endpoint
    const health = await new Promise((resolve, reject) => {
      http.get(`http://127.0.0.1:${port}/health`, (res) => {
        let body = "";
        res.on("data", (d) => (body += d));
        res.on("end", () => resolve({ status: res.statusCode, json: JSON.parse(body) }));
      }).on("error", reject);
    });
    assert.strictEqual(health.status, 200);
    assert.strictEqual(health.json.ok, true);
    console.log("[PASS] HTTP /health endpoint returns 200 OK");

    // 2. Connect two real clients & hello handshake
    await c1.connect();
    await c2.connect();
    const w1 = await c1.waitFor((m) => m.type === "welcome", 2000, "c1 welcome");
    const w2 = await c2.waitFor((m) => m.type === "welcome", 2000, "c2 welcome");
    assert(w1.clientId && w2.clientId && w1.clientId !== w2.clientId);

    c1.send({ type: "hello", name: "Srajan", avatarIndex: 0, coins: 81500, level: 12 });
    c2.send({ type: "hello", name: "Ananya", avatarIndex: 5, coins: 12400, level: 9 });
    const ack1 = await c1.waitFor((m) => m.type === "hello_ack", 2000, "c1 hello_ack");
    const ack2 = await c2.waitFor((m) => m.type === "hello_ack", 2000, "c2 hello_ack");
    assert.strictEqual(ack1.name, "Srajan");
    assert.strictEqual(ack2.name, "Ananya");
    assert.strictEqual(ack2.onlinePlayers, 2);
    console.log("[PASS] Two real WebSocket clients connected & registered");

    // 3. 1v1 Matchmaking Pairing
    c1.send({ type: "queue_join", mode: "Duel1v1", city: "NEW DELHI", entryCoins: 500, targetPlayers: 2 });
    await c1.waitFor((m) => m.type === "queue_joined", 2000, "c1 queue_joined");

    c2.send({ type: "queue_join", mode: "Duel1v1", city: "NEW DELHI", entryCoins: 500, targetPlayers: 2 });
    const mf1 = await c1.waitFor((m) => m.type === "match_found", 2000, "c1 match_found");
    const mf2 = await c2.waitFor((m) => m.type === "match_found", 2000, "c2 match_found");
    assert.strictEqual(mf1.opponents[0].name, "Ananya");
    assert.strictEqual(mf1.opponents[0].isBot, false);
    assert.strictEqual(mf2.opponents[0].name, "Srajan");

    const ms1 = await c1.waitFor((m) => m.type === "match_start", 2000, "c1 match_start");
    const ms2 = await c2.waitFor((m) => m.type === "match_start", 2000, "c2 match_start");
    assert.strictEqual(ms1.roomId, ms2.roomId);
    assert.strictEqual(ms1.seats[0].hand.length, 7);
    assert.strictEqual(ms1.seats[1].hand.length, 7);
    assert.deepStrictEqual(ms1.seats[0].hand, ms2.seats[0].hand);
    console.log(`[PASS] 1v1 real-player matchmaking & identical deck deal (${ms1.roomId})`);

    // 4. Out-of-turn cheat prevention + valid move sync
    const actorClient = ms1.currentTurnSeat === ms1.yourSeatIndex ? c1 : c2;
    const otherClient = actorClient === c1 ? c2 : c1;
    const actorSeat = ms1.currentTurnSeat;

    // Try illegal move from non-active seat
    const badHand = ms1.seats[1 - actorSeat].hand;
    otherClient.send({ type: "move_play", roomId: ms1.roomId, cardId: badHand[0].id, chosenColor: 0 });
    const rej = await otherClient.waitFor((m) => m.type === "move_rejected", 2000, "out-of-turn reject");
    assert(rej.reason.includes("turn"));

    // Active client either plays legal card or draws 1 card
    const actorHand = ms1.seats[actorSeat].hand;
    const legal = actorHand.find((c) => canPlayCard(c, ms1.topDiscard, ms1.activeColor));
    if (legal) {
      actorClient.send({ type: "move_play", roomId: ms1.roomId, cardId: legal.id, chosenColor: 2 });
      const ev1 = await c1.waitFor((m) => m.type === "match_event" && m.kind === "card_played", 2000, "c1 card_played");
      const ev2 = await c2.waitFor((m) => m.type === "match_event" && m.kind === "card_played", 2000, "c2 card_played");
      assert.strictEqual(ev1.playedCard.id, legal.id);
      assert.strictEqual(ev2.playedCard.id, legal.id);
    } else {
      actorClient.send({ type: "move_draw", roomId: ms1.roomId });
      const ev1 = await c1.waitFor((m) => m.type === "match_event" && m.kind === "card_drawn", 2000, "c1 card_drawn");
      const ev2 = await c2.waitFor((m) => m.type === "match_event" && m.kind === "card_drawn", 2000, "c2 card_drawn");
      assert.strictEqual(ev1.drawnCard.id, ev2.drawnCard.id);
    }
    console.log("[PASS] Out-of-turn rejected & synchronized move broadcasted to both clients");

    // 5. Real user-to-user live chat
    c2.send({ type: "chat", roomId: ms1.roomId, message: "Good luck Srajan!" });
    const chatOnC1 = await c1.waitFor((m) => m.type === "chat_message", 2000, "chat on c1");
    assert.strictEqual(chatOnC1.senderName, "Ananya");
    assert.strictEqual(chatOnC1.message, "Good luck Srajan!");
    console.log("[PASS] Real user-to-user live chat synced across room");

    // 6. Private Room create + join + live lobby state + start
    c1.send({ type: "create_room", code: "FLP-9901", maxPlayers: 4, isTeamMode: false, entryCoins: 500, tableTheme: "VegasGold" });
    const rs1 = await c1.waitFor((m) => m.type === "room_state" && m.code === "FLP-9901", 2000, "room_state host");
    assert.strictEqual(rs1.isHost, true);
    assert.strictEqual(rs1.members.length, 1);

    c2.send({ type: "join_room", code: "FLP-9901" });
    const rs2 = await c2.waitFor((m) => m.type === "room_state" && m.code === "FLP-9901" && m.members.length === 2, 2000, "room_state join");
    assert.strictEqual(rs2.isHost, false);
    assert.strictEqual(rs2.members[1].name, "Ananya");

    c1.send({ type: "start_room", fillBots: false });
    const pms1 = await c1.waitFor((m) => m.type === "match_start" && m.roomId === "FLP-9901", 2000, "private start c1");
    const pms2 = await c2.waitFor((m) => m.type === "match_start" && m.roomId === "FLP-9901", 2000, "private start c2");
    assert.strictEqual(pms1.seats.length, 2);
    assert.strictEqual(pms2.yourSeatIndex, 1);
    console.log("[PASS] Private Room FLP-9901 create, join, and synced match start verified");

    // 7. Natural / Gemini-ready bot_chat_request
    c1.send({
      type: "bot_chat_request",
      requestId: "req_1",
      botName: "Aanya",
      playerName: "Srajan",
      city: "NEW DELHI",
      eventType: "user_chat",
      gameContext: "Active color Red, 3 cards left",
      userMessage: "Nice move Aanya!",
      recentHistory: [],
    });
    const bcr = await c1.waitFor((m) => m.type === "bot_chat_reply" && m.requestId === "req_1", 2000, "bot_chat_reply");
    assert(bcr.message && bcr.message.length >= 2);
    assert(!bcr.message.toLowerCase().includes("handsome"));
    console.log(`[PASS] Bot chat reply verified (${bcr.source}): "${bcr.message}"`);

    // 8. Verify Gemini Interactions API steps[] parsing + Mixed Human+Bot room auto-reply
    const extractedSteps = extractTextFromGeminiInteraction({
      id: "int_abc",
      steps: [
        { type: "user_input", content: [{ type: "text", text: "hi" }] },
        { type: "model_output", content: [{ type: "text", text: "Chalo, show me your best cards!" }] },
      ],
    });
    assert.strictEqual(extractedSteps, "Chalo, show me your best cards!");

    c1.send({ type: "create_room", code: "FLP-8801", maxPlayers: 2, isTeamMode: false, entryCoins: 0, tableTheme: "Auto" });
    await c1.waitFor((m) => m.type === "room_state" && m.code === "FLP-8801", 2000, "mixed room create");
    c1.send({ type: "start_room", fillBots: true });
    await c1.waitFor((m) => m.type === "match_start" && m.roomId === "FLP-8801", 2000, "mixed room start");
    c1.send({ type: "chat", roomId: "FLP-8801", message: "Hey Aanya, ready?" });
    await c1.waitFor((m) => m.type === "chat_message" && m.senderName === "Srajan", 2000, "human echo");
    const botReply = await c1.waitFor((m) => m.type === "chat_message" && m.senderName !== "Srajan", 4000, "bot auto reply");
    assert(botReply.message && botReply.message.length >= 2);
    console.log(`[PASS] Gemini Interactions parser & live mixed-room bot reply verified: ${botReply.senderName} -> "${botReply.message}"`);

    // 9. Verify 4-player match continues after 1st/2nd finisher until only 1 player is left
    c1.send({ type: "create_room", code: "FLP-4444", maxPlayers: 4, isTeamMode: false, entryCoins: 500, tableTheme: "WinterSapphire" });
    await c1.waitFor((m) => m.type === "room_state" && m.code === "FLP-4444", 2000, "4p room create");
    c2.send({ type: "join_room", code: "FLP-4444" });
    await c2.waitFor((m) => m.type === "room_state" && m.code === "FLP-4444" && m.members.length === 2, 2000, "4p room join");
    c1.send({ type: "start_room", fillBots: true });
    const s4_1 = await c1.waitFor((m) => m.type === "match_start" && m.roomId === "FLP-4444", 2000, "4p start c1");
    await c2.waitFor((m) => m.type === "match_start" && m.roomId === "FLP-4444", 2000, "4p start c2");
    assert.strictEqual(s4_1.seats.length, 4);

    // Deterministically rig 1-card hands for quick 4P finish-order E2E test
    const room4 = server.rooms.get("FLP-4444");
    const m4 = room4.match;
    m4.topDiscard = { id: "rig_top", c: 0, t: 0, n: 5, p: 5 };
    m4.activeColor = 0;
    m4.isClockwise = true;
    m4.currentTurnSeat = 0;
    m4.seats[0].hand = [{ id: "rig_c0", c: 0, t: 0, n: 6, p: 6 }];
    m4.seats[1].hand = [{ id: "rig_c1", c: 0, t: 0, n: 7, p: 7 }];
    m4.seats[2].hand = [{ id: "rig_c2", c: 0, t: 0, n: 8, p: 8 }];
    m4.seats[3].hand = [
      { id: "rig_c3a", c: 1, t: 0, n: 9, p: 9 },
      { id: "rig_c3b", c: 2, t: 0, n: 4, p: 4 },
    ];

    // Seat 0 (Srajan) finishes #1 -> match MUST stay playing and advance to Seat 1 (Ananya)
    c1.send({ type: "move_play", roomId: "FLP-4444", cardId: "rig_c0", chosenColor: 0, declareUno: false });
    const evFinish1 = await c1.waitFor((m) => m.type === "match_event" && m.roomId === "FLP-4444" && m.kind === "card_played" && m.actorSeat === 0, 2000, "4p finisher 1");
    assert.strictEqual(evFinish1.finishedSeat, 0);
    assert.strictEqual(evFinish1.finishedRank, 1);
    assert.strictEqual(evFinish1.winnerSeat, -1, "Match must NOT stop when 1st player finishes!");
    assert.strictEqual(evFinish1.currentTurnSeat, 1);
    assert.strictEqual(m4.status, "playing");

    // Seat 1 (Ananya) finishes #2 -> match STILL continues to Seat 2 (bot)
    c2.send({ type: "move_play", roomId: "FLP-4444", cardId: "rig_c1", chosenColor: 0, declareUno: false });
    const evFinish2 = await c2.waitFor((m) => m.type === "match_event" && m.roomId === "FLP-4444" && m.kind === "card_played" && m.actorSeat === 1, 2000, "4p finisher 2");
    assert.strictEqual(evFinish2.finishedSeat, 1);
    assert.strictEqual(evFinish2.finishedRank, 2);
    assert.strictEqual(evFinish2.winnerSeat, -1, "Match must continue until only 1 active player remains!");
    assert.strictEqual(evFinish2.currentTurnSeat, 2);

    // Seat 2 (Bot) auto-plays last card -> Seat 3 is last player left -> match ends with [1, 2, 3, 4]!
    const evFinish3 = await c1.waitFor((m) => m.type === "match_event" && m.roomId === "FLP-4444" && m.kind === "card_played" && m.actorSeat === 2, 3000, "4p finisher 3");
    assert.strictEqual(evFinish3.finishedSeat, 2);
    assert.strictEqual(evFinish3.finishedRank, 3);
    assert.strictEqual(evFinish3.winnerSeat, 0, "Rank #1 finisher must be match winner!");
    assert.deepStrictEqual(evFinish3.seatsFinishRank, [1, 2, 3, 4]);
    assert.strictEqual(m4.status, "ended");
    console.log("[PASS] 4P match continued through #1 and #2 finishers until last player remained [1, 2, 3, 4]");

    // 10. Verify queue_fill_bots automatically fills missing seats with bots when no online opponents join
    c1.send({ type: "queue_join", mode: "Duel1v1", city: "LONDON", entryCoins: 2500, targetPlayers: 2 });
    await c1.waitFor((m) => m.type === "queue_joined" && m.city === "LONDON", 2000, "1v1 solo queue_joined");
    c1.send({ type: "queue_fill_bots" });
    const botFillStart = await c1.waitFor((m) => m.type === "match_start" && m.city === "LONDON", 2000, "1v1 bot-fill match_start");
    assert.strictEqual(botFillStart.seats.length, 2);
    assert.strictEqual(botFillStart.seats[0].isBot, false);
    assert.strictEqual(botFillStart.seats[1].isBot, true);
    console.log(`[PASS] Queue auto bot-fill verified when no online user joined (${botFillStart.seats[1].name} added)`);

    console.log("\nALL E2E MULTIPLAYER SERVER CHECKS PASSED!");
  } finally {
    c1.close();
    c2.close();
    await server.stop();
  }
}

runTests().catch((err) => {
  console.error("[FAIL]", err);
  process.exit(1);
});
