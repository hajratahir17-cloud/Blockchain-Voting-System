 (function() {
    console.log("[WIDGET] v3.0 (Personalized) Initializing...");
    const user = JSON.parse(localStorage.getItem("user")) || { role: 'Guest', email: '' };
    
    let pageName = window.location.pathname.split("/").pop().replace(".html", "") || "home";
    if(pageName.includes("?")) pageName = pageName.split("?")[0];
    if(pageName === "") pageName = "home";
    
    const displayPageName = pageName.replace(/_/g, ' ').toUpperCase();

    // UI HTML
    const chatHTML = `
        <div id="blockvote-ai" style="position: fixed; bottom: 30px; right: 30px; z-index: 10000; font-family: 'Inter', sans-serif;">
            <button id="ai-btn" style="width: 65px; height: 65px; border-radius: 22px; background: #064e3b; color: white; border: none; cursor: pointer; box-shadow: 0 10px 25px rgba(6,78,59,0.3); font-size: 28px; transition: transform 0.3s ease;" onmouseover="this.style.transform='scale(1.1)'" onmouseout="this.style.transform='scale(1)'">🤖</button>
            <div id="ai-window" style="display: none; position: absolute; bottom: 85px; right: 0; width: 380px; height: 600px; background: white; border: 1px solid #e2e8f0; border-radius: 30px; flex-direction: column; overflow: hidden; box-shadow: 0 20px 50px rgba(0,0,0,0.15);">
                <div style="background: #064e3b; padding: 20px; color: white; font-weight: 700; font-size: 14px; display: flex; align-items: center; gap: 10px; border-bottom: 4px solid #fbbf24;">
                    <span style="width: 8px; height: 8px; background: #fbbf24; border-radius: 50%; box-shadow: 0 0 10px #fbbf24;"></span> 
                    <span>AGENT: ${displayPageName}</span>
                </div>
                <div id="ai-msgs" style="flex: 1; padding: 20px; overflow-y: auto; color: #475569; font-size: 13px; background: #f8fafc; scroll-behavior: smooth;">
                    <div style="margin-bottom:15px;">
                        <span style="background:#064e3b; color:white; padding:12px 16px; border-radius:16px 16px 16px 0; display:inline-block; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1); line-height: 1.6;">
                            👋 <b>Hello ${user.name ? user.name.split(' ')[0] : ''}!</b><br>
                            I can answer questions about your <b>personal voting status</b> on this page.<br><br>
                            Select a topic below:
                        </span>
                    </div>
                    <div id="ai-suggestions" style="display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 20px;"></div>
                </div>
                <div id="ai-typing" style="display:none; padding: 10px 20px; color: #064e3b; font-size: 11px; font-weight: 700; background: #f0fdf4;">Sentinel is analyzing...</div>
                <div style="padding: 20px; background: white; border-top: 1px solid #e2e8f0; display: flex; gap: 10px;">
                    <input type="text" id="ai-input" placeholder="Ask about ${displayPageName.toLowerCase()}..." style="flex: 1; border: 2px solid #e2e8f0; padding: 12px; border-radius: 12px; font-size: 13px; outline: none; font-weight: 500; transition: border 0.2s;">
                    <button id="ai-send" style="background: #fbbf24; color: #064e3b; border: none; padding: 0 15px; border-radius: 12px; cursor: pointer; font-weight: 800; font-size: 18px;">→</button>
                </div>
            </div>
        </div>`;
    
    const oldWidget = document.getElementById("blockvote-ai");
    if(oldWidget) oldWidget.remove();
    document.body.insertAdjacentHTML('beforeend', chatHTML);
    
    const btn = document.getElementById('ai-btn');
    const win = document.getElementById('ai-window');
    const msgs = document.getElementById('ai-msgs');
    const suggestionsDiv = document.getElementById('ai-suggestions');
    const input = document.getElementById('ai-input');
    const send = document.getElementById('ai-send');
    const typing = document.getElementById('ai-typing');
    
    btn.onclick = () => { win.style.display = win.style.display === 'none' ? 'flex' : 'none'; };
    input.onfocus = () => input.style.borderColor = "#064e3b";
    input.onblur = () => input.style.borderColor = "#e2e8f0";

    async function loadSuggestions() {
        try {
            const res = await fetch(`/api/chatbot/suggestions?page=${pageName}`);
            const data = await res.json();
            suggestionsDiv.innerHTML = "";
            if(data.suggestions) {
                data.suggestions.forEach(q => {
                    const chip = document.createElement("button");
                    chip.innerText = q;
                    chip.style.cssText = `border: 1px solid #e2e8f0; background: white; color: #334155; padding: 8px 12px; border-radius: 12px; font-size: 11px; font-weight: 600; cursor: pointer; transition: all 0.2s ease; box-shadow: 0 1px 2px rgba(0,0,0,0.05); text-align: left; width: 100%; margin-bottom: 5px;`;
                    chip.onmouseover = () => { chip.style.background = "#ecfdf5"; chip.style.borderColor = "#064e3b"; chip.style.color = "#064e3b"; };
                    chip.onmouseout = () => { chip.style.background = "white"; chip.style.borderColor = "#e2e8f0"; chip.style.color = "#334155"; };
                    chip.onclick = () => { input.value = q; handleChat(); };
                    suggestionsDiv.appendChild(chip);
                });
            }
        } catch (e) { console.error("Error loading suggestions", e); }
    }

    async function handleChat() {
        const val = input.value.trim(); if(!val) return;
        if(suggestionsDiv) suggestionsDiv.style.display = 'none';

        msgs.innerHTML += `<div style="margin-bottom:15px; text-align:right;"><span style="background:#e2e8f0; color:#334155; padding:10px 14px; border-radius:16px 16px 0 16px; display:inline-block; font-weight:500;">${val}</span></div>`;
        input.value = ""; typing.style.display = "block"; msgs.scrollTop = msgs.scrollHeight;
        
        try {
            // UPDATED: Sending userEmail
            const payload = { 
                question: val, 
                role: user.role, 
                page: pageName,
                userEmail: user.email // <--- This allows the bot to lookup the user
            };
            
            const res = await fetch('/api/chatbot/ask', { 
                method: 'POST', 
                headers: {'Content-Type': 'application/json'}, 
                body: JSON.stringify(payload) 
            });
            const data = await res.json();
            msgs.innerHTML += `<div style="margin-bottom:15px;"><span style="background:#064e3b; color:white; padding:10px 14px; border-radius:16px 16px 16px 0; display:inline-block; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1); line-height: 1.5;">${data.answer}</span></div>`;
        } catch (err) { msgs.innerHTML += `<div style="color:red; font-size:10px;">Connection Failed.</div>`; }
        finally { typing.style.display = "none"; msgs.scrollTop = msgs.scrollHeight; }
    }
    
    send.onclick = handleChat;
    input.onkeypress = (e) => { if(e.key === 'Enter') handleChat(); };
    loadSuggestions();
})();