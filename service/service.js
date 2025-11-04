const WebSocket = require("ws");
const wss = new WebSocket.Server({ port: 8080 }); 
let peers = []; 
wss.on("connection", ws => { 
    peers.push(ws); 
    ws.on("message", msg => { 
        // 转发消息给其他客户端 
        peers.forEach(p => { 
            if (p !== ws) 
                p.send(msg.toString()); 
            }); 
        }); 
    ws.on("close", () => { 
        peers = peers.filter(p => p !== ws); 
    }); 
}); 
console.log("Signaling server started at ws://localhost:8080");