// Database with session tracking
let database = {
    users: [],
    loginSessions: [],  // FIX 2: Track login sessions
    games: [],
    bannedEmails: []
};

let lastBannedList = [];

// Backend API base (relative to http://localhost/kidslearn/)
const API_BASE = 'api';
// Disable TTS entirely per user request; use SFX only
const ENABLE_TTS = false;

// Current user and game state
let currentUser = null;
let gameState = {
    answeredQuestions: new Set()  // FIX 1: Track answered questions
};

// Quiz variables
let currentQuiz = null;
let currentQuestionIndex = 0;
let quizScore = 0;

// Greeting/session state
let greetSessionId = 0;

// Badge popup queue state
let badgePopupQueue = [];
let badgePopupActive = false;

// Audio bank for greeting and UI sfx
let currentTtsAudio = null;
let isSpeaking = false;
const sfx = { sting: null, click: null, confetti: null, correct: null, wrong: null, kikoWave: null, kikoPop: null };

// Level thresholds (total points required to be at Level n)
// Example: Level 1 -> 0, Level 2 -> 150, Level 3 -> 300, ... Level 10 -> 3000
const LEVEL_THRESHOLDS = [0,150,300,600,900,1200,1500,2000,2500,3000];

// Static badges map (Levels 1-10)
const BADGES = {
    1:  { name: 'Beginner',         emoji: '🏅', prize: { points: 0 } },
    2:  { name: 'Learner',          emoji: '🎖', prize: { points: 5 } },
    3:  { name: 'Bronze Explorer',  emoji: '🥉', prize: { points: 10 } },
    4:  { name: 'Silver Explorer',  emoji: '🥈', prize: { points: 20 } },
    5:  { name: 'Gold Challenger',  emoji: '🥇', prize: { points: 30 } },
    6:  { name: 'Rising Star',      emoji: '⭐',  prize: { points: 40 } },
    7:  { name: 'Sharp Thinker',    emoji: '🌟', prize: { points: 50 } },
    8:  { name: 'Champion',         emoji: '🏆', prize: { points: 60 } },
    9:  { name: 'Master Player',    emoji: '🥇', prize: { points: 80 } },
    10: { name: 'Legend',           emoji: '🏅', prize: { points: 100 } }
};

function initAudio() {
    try {
        sfx.sting = new Audio('/kidslearn/assets/sfx/login_sting.mp3');
        sfx.sting.volume = 0.35;
    } catch(e) {}
    try {
        sfx.click = new Audio('/kidslearn/assets/sfx/click.mp3');
        sfx.click.volume = 0.6;
    } catch(e) {}
    try {
        sfx.confetti = new Audio('/kidslearn/assets/sfx/confetti.mp3');
        sfx.confetti.volume = 0.5;
    } catch(e) {}
    try {
        sfx.correct = new Audio('/kidslearn/assets/sfx/correct.mp3');
        sfx.correct.volume = 0.6;
    } catch(e) {}
    try {
        sfx.wrong = new Audio('/kidslearn/assets/sfx/wrong.mp3');
        sfx.wrong.volume = 0.6;
    } catch(e) {}
    try {
        sfx.kikoWave = new Audio('/kidslearn/assets/sfx/kiko_wave.mp3');
        sfx.kikoWave.volume = 0.6;
    } catch(e) {}
    try {
        sfx.kikoPop = new Audio('/kidslearn/assets/sfx/kiko_pop.mp3');
        sfx.kikoPop.volume = 0.6;
    } catch(e) {}
}

function playSfx(name) {
    try {
        const a = sfx[name];
        if (!a) return;
        a.currentTime = 0;
        a.play().catch(()=>{});
    } catch(e) {}
}

function kikoReact(kind) {
    try {
        var target = document.querySelector('.greet-kiko') || document.querySelector('.kiko') || document.querySelector('.mascot');
        if (!target) return;
        var cls = (kind === 'good') ? 'pop-anim' : 'shake-anim';
        target.classList.remove('pop-anim');
        target.classList.remove('shake-anim');
        void target.offsetWidth; // reflow to restart animation
        target.classList.add(cls);
        setTimeout(function(){ target.classList.remove(cls); }, 420);
    } catch(e) {}
}

function stopAllAudio() {
    try { if (currentTtsAudio) { currentTtsAudio.pause(); currentTtsAudio = null; } } catch(e) {}
    try { if ('speechSynthesis' in window) window.speechSynthesis.cancel(); } catch(e) {}
}

// Initialize demo data
function initializeDemoData() {
    database.users = [];
    database.loginSessions = [];
    database.games = [];
    database.bannedEmails = [];
    refreshUsersFromApi();
    console.log('Initialized (server mode)');
}

// Save to localStorage
function saveToLocalStorage() { try {} catch(e) {} }

// Map API user (snake_case) to UI model (camelCase)
function mapApiUser(apiUser) {
	if (!apiUser) return null;
	return {
		id: apiUser.id,
		firstName: apiUser.first_name,
		lastName: apiUser.last_name,
		email: apiUser.email,
		username: apiUser.username,
		type: apiUser.user_type,
		totalPoints: apiUser.total_points,
		gamesPlayed: apiUser.games_played,
		level: apiUser.level,
		streak: apiUser.streak
	};
}

// Simple helpers for API calls
async function apiGet(path) {
	const res = await fetch(path, { method: 'GET' });
	let json = null;
	try { json = await res.json(); } catch (e) {}
	if (!res.ok) {
		const err = new Error('Request failed');
		err.status = res.status;
		err.body = json;
		throw err;
	}
	return json;
}

async function apiPost(path, payload) {
	const res = await fetch(path, {
		method: 'POST',
		headers: { 'Content-Type': 'application/json' },
		body: JSON.stringify(payload || {})
	});
	let json = null;
	try { json = await res.json(); } catch (e) {}
	if (!res.ok) {
		const err = new Error('Request failed');
		err.status = res.status;
		err.body = json;
		throw err;
	}
	return json;
}

// Refresh local cache of users from the backend
async function refreshUsersFromApi() {
	try {
		const data = await apiGet(API_BASE + '/users');
		database.users = (data.users || []).map(mapApiUser);
	} catch (e) {
		// ignore; backend may be unavailable
    }
}

// FIX 2: Get device information for session tracking
function getDeviceInfo() {
    const ua = navigator.userAgent;
    let deviceType = 'Desktop';
    let browser = 'Unknown';
    
    if (/Mobile|Android|iPhone|iPad/.test(ua)) {
        deviceType = /Tablet|iPad/.test(ua) ? 'Tablet' : 'Mobile';
    }
    
    if (/Chrome/.test(ua) && !/Edge/.test(ua)) browser = 'Chrome';
    else if (/Firefox/.test(ua)) browser = 'Firefox';
    else if (/Safari/.test(ua) && !/Chrome/.test(ua)) browser = 'Safari';
    else if (/Edge/.test(ua)) browser = 'Edge';
    
    return {
        type: deviceType,
        browser: browser,
        userAgent: ua.substring(0, 50) + '...'
    };
}

// FIX 2: Create login session
function createLoginSession(user) {
    const deviceInfo = getDeviceInfo();
    const session = {
        userId: user.id,
        userName: user.firstName + ' ' + user.lastName,
        userEmail: user.email,
        deviceType: deviceInfo.type,
        browser: deviceInfo.browser,
        loginTime: new Date().toISOString(),
        ipAddress: '192.168.' + Math.floor(Math.random() * 255) + '.' + Math.floor(Math.random() * 255)
    };
    
    if (!database.loginSessions) database.loginSessions = [];
    database.loginSessions.push(session);
    
    // Keep only last 50 sessions
    if (database.loginSessions.length > 50) {
        database.loginSessions = database.loginSessions.slice(-50);
    }
    
    saveToLocalStorage();
    return session;
}

// Show page function
function showPage(pageId) {
    const pages = document.querySelectorAll('.page');
    pages.forEach(page => page.classList.remove('active'));
    
    const targetPage = document.getElementById(pageId);
    if (targetPage) {
        targetPage.classList.add('active');
    }
    
    // Load specific page content
    if (pageId === 'parentDashboard' && currentUser) {
        loadChildrenList();
    } else if (pageId === 'adminPanel' && currentUser) {
        loadUsersSummary();
        loadSessionsSummary();
        loadAdminAnalytics();
    } else if (pageId === 'dashboard' && currentUser) {
        ensureLevelConsistency();
        document.getElementById('userName').textContent = currentUser.firstName;
        document.getElementById('gamesPlayed').textContent = currentUser.gamesPlayed || 0;
        document.getElementById('totalPoints').textContent = currentUser.totalPoints || 0;
        updatePointsDisplay();
        loadLeaderboard();
    } else if (pageId === 'games' && currentUser) {
        ensureLevelConsistency();
        updatePointsDisplay();
    }
    
    updateNavigation();
}

// Update navigation based on user type
function updateNavigation() {
    const navMenu = document.getElementById('navMenu');
    if (!navMenu) return;
    
    if (currentUser) {
        let navHTML = '<li class="nav-item"><a href="#" onclick="showPage(\'home\')">Home</a></li>';
        
        if (currentUser.type === 'child') {
            navHTML += '<li class="nav-item"><a href="#" onclick="showPage(\'dashboard\')">Dashboard</a></li>';
            navHTML += '<li class="nav-item"><a href="#" onclick="showPage(\'games\')">Games</a></li>';
            navHTML += '<li class="nav-item"><a href="#" onclick="showPage(\'quiz\')">Quiz</a></li>';
        } else if (currentUser.type === 'parent') {
            navHTML += '<li class="nav-item"><a href="#" onclick="showPage(\'parentDashboard\')">Parent Dashboard</a></li>';
            navHTML += '<li class="nav-item"><a href="#" onclick="showPage(\'addChild\')">Add Child</a></li>';
        } else if (currentUser.type === 'admin') {
            navHTML += '<li class="nav-item"><a href="#" onclick="showPage(\'adminPanel\')">Admin Panel</a></li>';
        }
        
        navHTML += '<li class="nav-item"><a href="#" onclick="logout()">Logout (' + currentUser.firstName + ')</a></li>';
        navMenu.innerHTML = navHTML;
    } else {
        navMenu.innerHTML = 
            '<li class="nav-item"><a href="#" onclick="showPage(\'home\')">Home</a></li>' +
            '<li class="nav-item"><a href="#" onclick="showPage(\'login\')">Login</a></li>' +
            '<li class="nav-item"><a href="#" onclick="showPage(\'register\')">Register</a></li>';
    }
}

// Update points display
function updatePointsDisplay() {
    if (!currentUser) return;
    
    document.getElementById('displayPoints').textContent = currentUser.totalPoints || 0;
    document.getElementById('displayStreak').textContent = currentUser.streak || 0;
    document.getElementById('displayLevel').textContent = currentUser.level || 1;
    const rank = getUserRank(currentUser);
    document.getElementById('displayRank').textContent = rank ? ('#' + rank) : '#-';
    // Also update dashboard quick stats if present
    var dashPts = document.getElementById('totalPoints');
    if (dashPts) dashPts.textContent = currentUser.totalPoints || 0;
    var dashGames = document.getElementById('gamesPlayed');
    if (dashGames) dashGames.textContent = currentUser.gamesPlayed || 0;

    // Level progress calculations
    const prog = computeLevelProgress(currentUser);
    const dashBar = document.getElementById('dashboardLevelProgressBar');
    if (dashBar) {
        dashBar.style.width = (prog.pct || 0) + '%';
        dashBar.title = prog.gained + '/' + prog.span + ' points this level';
    }
    const dashTxt = document.getElementById('dashboardLevelProgressText');
    if (dashTxt) dashTxt.textContent = 'Level ' + (currentUser.level || 1) + ' → ' + prog.nextLevel + ': ' + prog.pct + '% (' + prog.gained + '/' + prog.span + ' points) • ' + prog.remaining + ' to next';
    const gamesBar = document.getElementById('gamesLevelProgressBar');
    if (gamesBar) {
        gamesBar.style.width = (prog.pct || 0) + '%';
        gamesBar.title = prog.gained + '/' + prog.span + ' points this level';
    }
    const gamesTxt = document.getElementById('gamesLevelProgressText');
    if (gamesTxt) gamesTxt.textContent = 'Level ' + (currentUser.level || 1) + ' → ' + prog.nextLevel + ': ' + prog.pct + '% (' + prog.gained + '/' + prog.span + ' points) • ' + prog.remaining + ' to next';

    // Update Badge card
    try {
        var badge = BADGES[currentUser.level] || BADGES[1];
        var emojiEl = document.getElementById('badgeEmoji');
        if (emojiEl && badge && badge.emoji) emojiEl.textContent = badge.emoji;
        var nameEl = document.getElementById('badgeName');
        if (nameEl && badge) nameEl.textContent = badge.name;
        var nextEl = document.getElementById('badgeNext');
        if (nextEl) {
            var nextReq = getRequiredPointsForLevel(prog.nextLevel);
            var remainToNext = Math.max(0, nextReq - (currentUser.totalPoints || 0));
            nextEl.textContent = 'Next badge in ' + remainToNext + ' pts';
        }
    } catch(e) {}
}

// Leaderboard
async function loadLeaderboard() {
    const tbody = document.getElementById('leaderboardBody');
    if (!tbody) return;
    tbody.innerHTML = '';
    try {
        const data = await apiGet(API_BASE + '/leaderboard');
        const list = (data && data.leaderboard) || [];
        list.forEach((u, idx) => {
            const row = tbody.insertRow();
            const name = (u.first_name || '') + ' ' + (u.last_name || '');
            row.innerHTML =
                '<td>' + (idx + 1) + '</td>' +
                '<td>' + name + '</td>' +
                '<td>' + (u.total_points || 0) + '</td>' +
                '<td>' + (u.level || 1) + '</td>';
        });
    } catch (e) {
        if (!database || !database.users) return;
        const sorted = getChildrenSorted().slice(0, 10);
    sorted.forEach((u, idx) => {
        const row = tbody.insertRow();
        row.innerHTML =
            '<td>' + (idx + 1) + '</td>' +
            '<td>' + u.firstName + ' ' + (u.lastName||'') + '</td>' +
            '<td>' + (u.totalPoints||0) + '</td>' +
            '<td>' + (u.level||1) + '</td>';
    });
    }
}

function getChildrenSorted() {
    const children = (database.users || []).filter(u => u.type === 'child');
    children.sort((a,b) => {
        const p = (b.totalPoints||0) - (a.totalPoints||0);
        if (p !== 0) return p;
        const l = (b.level||1) - (a.level||1);
        if (l !== 0) return l;
        return (a.firstName||'').localeCompare(b.firstName||'');
    });
    return children;
}

function getUserRank(user) {
    if (!user) return null;
    const sorted = getChildrenSorted();
    const idx = sorted.findIndex(u => u.email === user.email);
    return idx === -1 ? null : (idx + 1);
}

// Determine level thresholds and progress
function computeLevelProgress(user) {
    const level = Math.max(1, parseInt(user.level || 1, 10));
    const total = Math.max(0, parseInt(user.totalPoints || 0, 10));
    const thresholds = LEVEL_THRESHOLDS;
    const last = thresholds[thresholds.length - 1];
    const curThreshold = level <= thresholds.length ? thresholds[level - 1] : (last + 500 * (level - thresholds.length - 1 + 1));
    const nextThreshold = level < thresholds.length ? thresholds[level] : (last + 500 * (level - thresholds.length + 1));
    const gained = Math.max(0, total - curThreshold);
    const span = Math.max(1, nextThreshold - curThreshold);
    const pct = Math.min(100, Math.round((gained / span) * 100));
    const remaining = Math.max(0, nextThreshold - total);
    return { level: level, nextLevel: level + 1, pct: pct, remaining: remaining, gained: gained, span: span };
}

// Games: router
function openGame(game) {
    if (!currentUser || currentUser.type !== 'child') {
        alert('Please login with a child account to play.');
        return;
    }
    document.getElementById('mathGame').style.display = 'none';
    document.getElementById('wordGame').style.display = 'none';
    document.getElementById('memoryGame').style.display = 'none';
    if (game === 'math') {
        document.getElementById('mathGame').style.display = 'block';
        startMathGame();
    } else if (game === 'word') {
        document.getElementById('wordGame').style.display = 'block';
        startWordGame();
    } else if (game === 'memory') {
        document.getElementById('memoryGame').style.display = 'block';
        startMemoryGame();
    }
    playSfx('sting');
    kikoReact('good');
}

function closeGame() {
    document.getElementById('mathGame').style.display = 'none';
    document.getElementById('wordGame').style.display = 'none';
    document.getElementById('memoryGame').style.display = 'none';
}

// Math Adventure
let mathCurrent = null;
function startMathGame() {
    nextMathQuestion();
}

function nextMathQuestion() {
    const a = Math.floor(1 + Math.random() * 10);
    const b = Math.floor(1 + Math.random() * 10);
    const ops = ['+','-','×'];
    const op = ops[Math.floor(Math.random()*ops.length)];
    let answer = 0;
    if (op === '+') answer = a + b;
    else if (op === '-') answer = a - b;
    else answer = a * b;
    mathCurrent = { a, b, op, answer };
    const q = document.getElementById('mathQuestion');
    if (q) q.textContent = `What is ${a} ${op} ${b}?`;
    const input = document.getElementById('mathAnswer');
    if (input) input.value = '';
    const fb = document.getElementById('mathFeedback');
    if (fb) fb.textContent = '';
}

function submitMathAnswer() {
    const input = document.getElementById('mathAnswer');
    if (!input || mathCurrent == null) return;
    const val = parseInt(input.value, 10);
    const fb = document.getElementById('mathFeedback');
    if (Number.isNaN(val)) {
        if (fb) fb.textContent = 'Please enter a number';
        return;
    }
    if (val === mathCurrent.answer) {
        if (fb) fb.textContent = 'Great job! +15 points';
        awardPoints(15);
        playSfx('correct');
        kikoReact('good');
        trackGameProgress({ game: 'math', plays: 1, correct: 1, bestStreak: 1 });
    } else {
        if (fb) fb.textContent = 'Not quite, try the next one!';
        playSfx('wrong');
        kikoReact('bad');
        trackGameProgress({ game: 'math', plays: 1, wrong: 1, bestStreak: 0 });
    }
}

// Word Challenge
const WORDS = ['apple','happy','tiger','puzzle','robot','music','smile','water','green','sunny'];
let currentWord = '';
function startWordGame() {
    currentWord = WORDS[Math.floor(Math.random()*WORDS.length)];
    const scrambled = scramble(currentWord);
    const el = document.getElementById('scrambledWord');
    if (el) el.textContent = scrambled.toUpperCase();
    const input = document.getElementById('wordInput');
    if (input) input.value = '';
    const fb = document.getElementById('wordFeedback');
    if (fb) fb.textContent = '';
    playSfx('click');
}

function scramble(word) {
    const arr = word.split('');
    for (let i = arr.length - 1; i > 0; i--) {
        const j = Math.floor(Math.random() * (i + 1));
        [arr[i], arr[j]] = [arr[j], arr[i]];
    }
    return arr.join('');
}

function checkWordAnswer() {
    const input = document.getElementById('wordInput');
    const fb = document.getElementById('wordFeedback');
    if (!input) return;
    const guess = (input.value || '').trim().toLowerCase();
    if (!guess) {
        if (fb) fb.textContent = 'Type your answer';
        return;
    }
    if (guess === currentWord) {
        if (fb) fb.textContent = 'Correct! +10 points';
        awardPoints(10);
        playSfx('correct');
        kikoReact('good');
        trackGameProgress({ game: 'word', plays: 1, correct: 1, bestStreak: 1 });
    } else {
        if (fb) fb.textContent = 'Oops, try again or get a new word!';
        playSfx('wrong');
        kikoReact('bad');
        trackGameProgress({ game: 'word', plays: 1, wrong: 1, bestStreak: 0 });
    }
}

// Memory Match
let memoryState = { first: null, second: null, lock: false, matches: 0 };
function startMemoryGame() {
    const grid = document.getElementById('memoryGrid');
    if (!grid) return;
    const emojis = ['🍎','🐶','🚗','⭐','🎈','🍰','🌈','🐱'];
    const deck = [...emojis, ...emojis]
        .sort(() => Math.random() - 0.5)
        .map((val, idx) => ({ id: idx, val, matched: false }));
    grid.innerHTML = '';
    memoryState = { first: null, second: null, lock: false, matches: 0 };
    deck.forEach(card => {
        const div = document.createElement('div');
        div.className = 'memory-card hidden';
        div.dataset.value = card.val;
        div.dataset.id = card.id;
        div.onclick = () => flipMemoryCard(div);
        div.textContent = '';
        grid.appendChild(div);
    });
    playSfx('click');
}

function flipMemoryCard(cardEl) {
    if (memoryState.lock || cardEl.classList.contains('matched') || cardEl.classList.contains('revealed')) return;
    cardEl.classList.remove('hidden');
    cardEl.classList.add('revealed');
    cardEl.textContent = cardEl.dataset.value;
    if (!memoryState.first) {
        memoryState.first = cardEl;
        return;
    }
    memoryState.second = cardEl;
    memoryState.lock = true;
    const isMatch = memoryState.first.dataset.value === memoryState.second.dataset.value;
    setTimeout(() => {
        if (isMatch) {
            memoryState.first.classList.remove('revealed');
            memoryState.second.classList.remove('revealed');
            memoryState.first.classList.add('matched');
            memoryState.second.classList.add('matched');
            memoryState.matches++;
            awardPoints(5);
            playSfx('correct');
            kikoReact('good');
            trackGameProgress({ game: 'memory', plays: 1, correct: 1, bestStreak: memoryState.matches });
        } else {
            memoryState.first.classList.remove('revealed');
            memoryState.second.classList.remove('revealed');
            memoryState.first.classList.add('hidden');
            memoryState.second.classList.add('hidden');
            memoryState.first.textContent = '';
            memoryState.second.textContent = '';
            playSfx('wrong');
            kikoReact('bad');
            trackGameProgress({ game: 'memory', plays: 1, wrong: 1, bestStreak: memoryState.matches });
        }
        memoryState.first = null;
        memoryState.second = null;
        memoryState.lock = false;
    }, 650);
}

async function awardPoints(points) {
    if (!currentUser || currentUser.type !== 'child') return;
    // Optimistic UI update for instant feedback
    try {
        const prevPts = parseInt(currentUser.totalPoints || 0, 10);
        currentUser.totalPoints = prevPts + (parseInt(points, 10) || 0);
        // Optimistically bump games played and streak on wins
        currentUser.gamesPlayed = (parseInt(currentUser.gamesPlayed || 0, 10) + 1);
        if (points > 0) {
            currentUser.streak = (parseInt(currentUser.streak || 0, 10) + 1);
            showStreakToast(currentUser.streak);
        }
        const expectedLevel = computeLevelFromPoints(currentUser.totalPoints||0);
        if ((currentUser.level||1) < expectedLevel) {
            currentUser.level = expectedLevel;
        }
        updatePointsDisplay();
    } catch(e) {}
    try {
        const data = await apiPost(API_BASE + '/me/update-stats', {
            // For child users, username may be set while email may be empty
            email: currentUser.email,
            username: currentUser.username || undefined,
            deltaPoints: points,
            deltaGames: 1,
            deltaStreak: points > 0 ? 1 : 0,
            levelUp: 0
        });
        const updated = mapApiUser(data.user);
        if (updated) currentUser = updated;
        // Rewards popup and badge modal queue
        if (data.rewards && data.rewards.length) {
            showRewardPopup(data.rewards);
            // Queue badge popups for any level_up entries (in order)
            try {
                data.rewards.forEach(function(r){
                    if ((r.code||'').indexOf('level_up_') === 0) {
                        var lv = parseInt((r.code||'').split('_').pop(), 10) || (currentUser.level||1);
                        enqueueBadgePopup(lv);
                    }
                });
                runBadgePopupQueue();
            } catch(e) {}
            // If a bonus points reward exists, announce and refresh displays
            var hasBonus = data.rewards.some(function(r){ return (r.code||'').indexOf('bonus_lv_') === 0; });
            if (hasBonus) {
                playSfx('confetti');
                launchConfetti(80, 1800);
            }
        }
    } catch (e) {}
    ensureLevelConsistency();
    updatePointsDisplay();
    loadLeaderboard();
}

// Small floating toast for streak increments
function showStreakToast(newStreak) {
    try {
        const toast = document.createElement('div');
        toast.textContent = '🔥 Streak +' + 1 + ' (x' + newStreak + ')';
        toast.style.position = 'fixed';
        toast.style.right = '16px';
        toast.style.bottom = '16px';
        toast.style.padding = '10px 14px';
        toast.style.borderRadius = '12px';
        toast.style.fontWeight = '800';
        toast.style.color = '#fff';
        toast.style.background = 'linear-gradient(45deg,#ff6b6b,#ffa500)';
        toast.style.boxShadow = '0 10px 20px rgba(0,0,0,0.15)';
        toast.style.zIndex = '2500';
        toast.style.opacity = '0';
        toast.style.transform = 'translateY(8px)';
        toast.style.transition = 'opacity 200ms ease, transform 200ms ease';
        document.body.appendChild(toast);
        requestAnimationFrame(function(){ toast.style.opacity = '1'; toast.style.transform = 'translateY(0)'; });
        setTimeout(function(){ toast.style.opacity = '0'; toast.style.transform = 'translateY(8px)'; }, 1200);
        setTimeout(function(){ try { toast.remove(); } catch(e) {} }, 1500);
    } catch(e) {}
}

// On load or on navigation, ensure client matches server-derived level math
function ensureLevelConsistency() {
    if (!currentUser) return;
    const expectedLevel = computeLevelFromPoints(currentUser.totalPoints||0);
    if ((currentUser.level||1) !== expectedLevel) {
        currentUser.level = expectedLevel;
    }
}

function computeLevelFromPoints(totalPoints) {
    let level = 1;
    const thresholds = LEVEL_THRESHOLDS;
    for (let i = thresholds.length - 1; i >= 0; i--) {
        if (totalPoints >= thresholds[i]) { level = i + 1; break; }
    }
    if (totalPoints > thresholds[thresholds.length - 1]) {
        const extra = Math.floor((totalPoints - thresholds[thresholds.length - 1]) / 500);
        level = thresholds.length + extra;
    }
    return Math.max(1, level);
}

// Badge gallery modal helpers
function openBadgeGallery() {
    try {
        var modal = document.getElementById('badgeModal');
        var grid = document.getElementById('badgeGrid');
        if (!modal || !grid) return;
        grid.innerHTML = '';
        var totalPts = (currentUser && currentUser.totalPoints) ? parseInt(currentUser.totalPoints,10) : 0;
        for (var lv = 1; lv <= 10; lv++) {
            var b = BADGES[lv];
            var req = getRequiredPointsForLevel(lv);
            var unlocked = totalPts >= req;
            var card = document.createElement('div');
            card.className = 'badge-card' + (unlocked ? '' : ' locked');
            card.style.position = 'relative';
            card.innerHTML = ''+
                '<div style="font-size:36px; line-height:1;">' + (b && b.emoji ? b.emoji : '🏅') + '</div>' +
                '<div class="badge-title">' + (b ? b.name : ('Level '+lv)) + '</div>' +
                '<div class="badge-prize">Required: ' + req + ' pts</div>';
            if (unlocked) {
                var rib = document.createElement('div');
                rib.className = 'badge-ribbon';
                rib.textContent = 'Unlocked ✓';
                card.appendChild(rib);
            }
            grid.appendChild(card);
        }
        modal.style.display = 'flex';
    } catch(e) {}
}

function closeBadgeGallery() {
    var modal = document.getElementById('badgeModal');
    if (modal) modal.style.display = 'none';
}

function getRequiredPointsForLevel(level) {
    const thresholds = LEVEL_THRESHOLDS;
    if (level <= thresholds.length) return thresholds[level - 1];
    const last = thresholds[thresholds.length - 1];
    return last + 500 * (level - thresholds.length);
}

// Track per-game progress for parent dashboard
async function trackGameProgress(payload) {
    try {
        if (!currentUser || currentUser.type !== 'child') return;
        await apiPost(API_BASE + '/me/update-game', Object.assign({ email: currentUser.email }, payload));
    } catch (e) {}
}

function showRewardPopup(rewards) {
    try {
        const wrap = document.createElement('div');
        wrap.style.position = 'fixed';
        wrap.style.inset = '0';
        wrap.style.display = 'flex';
        wrap.style.alignItems = 'center';
        wrap.style.justifyContent = 'center';
        wrap.style.background = 'rgba(0,0,0,0.35)';
        wrap.style.zIndex = '3000';
        // Group rewards into a readable line and include badge emoji if code/title match known badge
        wrap.innerHTML = '<div class="reward-popup">\
            <div class="reward-inner">\
                <h3>🎉 Congratulations!</h3>\
                <div class="reward-list">' + rewards.map(function(r){ return '<div class="reward-item">'+ (r.icon||'🏅') +' '+ (r.title||'Reward') +'</div>'; }).join('') + '</div>\
                <div style="font-size:.9rem;color:#666;margin-bottom:.5rem;">You earned a badge or prize. Keep it up!</div>\
                <button class="greet-btn" id="rewardCloseBtn">Awesome!</button>\
            </div>\
        </div>';
        document.body.appendChild(wrap);
        playSfx('confetti');
        launchConfetti(80, 1800);
        document.getElementById('rewardCloseBtn').onclick = function(){ wrap.remove(); };
    } catch(e) {}
}

function enqueueBadgePopup(level) {
    if (!level || level < 1) return;
    badgePopupQueue.push(level);
}

function runBadgePopupQueue() {
    if (badgePopupActive) return;
    if (!badgePopupQueue.length) return;
    const level = badgePopupQueue.shift();
    badgePopupActive = true;
    showBadgeLevelModal(level, function(){
        badgePopupActive = false;
        runBadgePopupQueue();
    });
}

function showBadgeLevelModal(level, onClose) {
    try {
        const b = BADGES[level] || BADGES[1];
        const remaining = Math.max(0, getRequiredPointsForLevel(level+1) - (currentUser.totalPoints||0));
        const wrap = document.createElement('div');
        wrap.style.position = 'fixed';
        wrap.style.inset = '0';
        wrap.style.display = 'flex';
        wrap.style.alignItems = 'center';
        wrap.style.justifyContent = 'center';
        wrap.style.background = 'rgba(0,0,0,0.45)';
        wrap.style.zIndex = '3200';
        wrap.innerHTML = ''+
            '<div style="background:#fff;border-radius:18px;max-width:420px;width:92vw;padding:18px 18px 14px;box-shadow:0 20px 40px rgba(0,0,0,0.25); text-align:center;">'+
                '<div style="font-weight:800;color:#333;font-size:1.1rem;">🎉 Congratulations!</div>'+
                '<div style="margin:12px 0 8px;font-size:56px;line-height:1;">'+(b.emoji||'🏅')+'</div>'+
                '<div style="font-weight:800;font-size:1.15rem;margin-bottom:4px;">You unlocked '+(b.name||('Level '+level))+'</div>'+
                '<div style="color:#666;font-size:.95rem;margin-bottom:12px;">Level '+level+' badge earned. '+(remaining>0? (remaining+' pts to next badge') : 'You are at the top for now!')+'</div>'+
                '<div style="display:flex;gap:.5rem;justify-content:center;">'+
                    '<button class="greet-btn" id="badgeContinueBtn" style="max-width:160px;">Continue</button>'+
                    '<button class="greet-btn" id="badgeViewBtn" style="max-width:160px;background:#2196F3;">View Badges</button>'+
                '</div>'+
            '</div>';
        document.body.appendChild(wrap);
        playSfx('confetti');
        launchConfetti(80, 1600);
        document.getElementById('badgeContinueBtn').onclick = function(){ try { wrap.remove(); } catch(e) {} if (onClose) onClose(); };
        document.getElementById('badgeViewBtn').onclick = function(){ try { wrap.remove(); } catch(e) {} openBadgeGallery(); if (onClose) onClose(); };
    } catch(e) { if (onClose) onClose(); }
}

// Toggle registration fields
function toggleRegistrationFields() {
    const userType = document.getElementById('userType').value;
    const childFields = document.getElementById('childFields');
    const adminFields = document.getElementById('adminFields');
    const emailInput = document.getElementById('regEmail');
    const passwordInput = document.getElementById('regPassword');
    
    if (childFields) childFields.style.display = 'none';
    if (adminFields) adminFields.style.display = 'none';
    
    if (userType === 'child' && childFields) {
        childFields.style.display = 'block';
        // Hide email/password for child, they use username+PIN
        try { if (emailInput) emailInput.closest('.form-group').style.display = 'none'; } catch(e) {}
        try { if (passwordInput) passwordInput.closest('.form-group').style.display = 'none'; } catch(e) {}
    } else if (userType === 'admin' && adminFields) {
        adminFields.style.display = 'block';
        try { if (emailInput) emailInput.closest('.form-group').style.display = ''; } catch(e) {}
        try { if (passwordInput) passwordInput.closest('.form-group').style.display = ''; } catch(e) {}
    } else {
        // parent
        try { if (emailInput) emailInput.closest('.form-group').style.display = ''; } catch(e) {}
        try { if (passwordInput) passwordInput.closest('.form-group').style.display = ''; } catch(e) {}
    }
}

// Register user
async function registerUser(event) {
    event.preventDefault();
    
    const formData = new FormData(event.target);
    const userData = Object.fromEntries(formData);
    
    // Clear errors
    document.querySelectorAll('.error').forEach(error => error.textContent = '');
    
    // Validation
    let hasErrors = false;
    
    if (!userData.userType) {
        document.getElementById('userTypeError').textContent = 'Please select account type';
        hasErrors = true;
    }
    
    if (!userData.firstName || !userData.firstName.trim()) {
        document.getElementById('firstNameError').textContent = 'First name required';
        hasErrors = true;
    }
    
    if (!userData.lastName || !userData.lastName.trim()) {
        document.getElementById('lastNameError').textContent = 'Last name required';
        hasErrors = true;
    }
    
    if (userData.userType !== 'child') {
    if (!userData.email || !userData.email.includes('@')) {
        document.getElementById('emailError').textContent = 'Valid email required';
        hasErrors = true;
    }
    if (!userData.password || userData.password.length < 6) {
        document.getElementById('passwordError').textContent = 'Password must be 6+ characters';
        hasErrors = true;
        }
    }
    
    // Check banned email locally (optional)
    if ((database.bannedEmails || []).includes((userData.email||'').toLowerCase().trim())) {
        document.getElementById('emailError').textContent = 'Email is banned';
        hasErrors = true;
    }
    
    // Type-specific validation
    if (userData.userType === 'child') {
        if (!userData.age || userData.age < 5 || userData.age > 12) {
            document.getElementById('ageError').textContent = 'Age must be 5-12';
            hasErrors = true;
        }
        if (!userData.parentEmail || !userData.parentEmail.includes('@')) {
            document.getElementById('parentEmailError').textContent = 'Valid parent email required';
            hasErrors = true;
        }
        if (!userData.username || userData.username.length < 3) {
            document.getElementById('childUsernameError').textContent = 'Username must be 3+ characters';
            hasErrors = true;
        }
        if (!userData.pin || String(userData.pin).length < 4) {
            document.getElementById('childPinError').textContent = 'PIN must be 4+ digits';
            hasErrors = true;
        }
    }
    
    if (userData.userType === 'admin' && userData.adminCode !== 'ADMIN2025') {
        document.getElementById('adminCodeError').textContent = 'Invalid admin code';
        hasErrors = true;
    }
    
    if (hasErrors) return false;
    
    // Build payload and send to backend
    const payload = {
        email: (userData.email || '').toLowerCase().trim(),
        password: userData.password,
        username: (userData.username || '').trim(),
        pin: (userData.pin || '').trim(),
        firstName: (userData.firstName || '').trim(),
        lastName: (userData.lastName || '').trim(),
        type: userData.userType
    };
    if (userData.userType === 'child') {
        payload.age = parseInt(userData.age, 10);
        payload.parentEmail = (userData.parentEmail || '').toLowerCase().trim();
    }

    try {
        const res = await apiPost(API_BASE + '/register', payload);
        if (!res || !res.success || !res.id) throw new Error('create_failed');
        await refreshUsersFromApi();
    alert('Registration successful! You can now login.');
    event.target.reset();
    showPage('login');
    } catch (e) {
        const code = (e && e.body && e.body.error) || '';
        if (code === 'email_exists') {
            document.getElementById('emailError').textContent = 'Email already exists';
        } else if (code === 'email_banned') {
            document.getElementById('emailError').textContent = 'Email is banned';
        } else if (code === 'username_exists') {
            const el = document.getElementById('childUsernameError');
            if (el) el.textContent = 'Username already taken';
        } else if (code === 'invalid_username') {
            const el = document.getElementById('childUsernameError');
            if (el) el.textContent = 'Username must be 3–16 (letters, numbers, underscore)';
        } else if (code === 'invalid_input') {
            // Generic child validation error
            const ue = document.getElementById('childUsernameError');
            const pe = document.getElementById('childPinError');
            if (ue) ue.textContent = 'Please enter a valid username';
            if (pe) pe.textContent = 'Please enter a 4+ digit PIN';
        } else {
            alert('Registration failed. Please try again.');
        }
    }
    return false;
}

// Login user
async function loginUser(event) {
    event.preventDefault();
    
    const formData = new FormData(event.target);
    const email = formData.get('email');
    const password = formData.get('password');
    
    try {
        const device = getDeviceInfo();
        const data = await apiPost(API_BASE + '/login', {
            email,
            password,
            deviceType: device.type,
            browser: device.browser
        });
        const user = mapApiUser(data && data.user);
        if (!user) throw new Error('no_user');
        currentUser = user;
        try {
            localStorage.setItem('kidslearn_current', user.email);
            // New session marker to ensure greeting happens per login
            greetSessionId = Date.now();
        } catch(e) {}
        
        // Local session log for UI
        createLoginSession(user);
        
        alert('Welcome back, ' + user.firstName + '!');
        event.target.reset();
        
        if (user.type === 'child') {
            showPage('dashboard');
        } else if (user.type === 'parent') {
            showPage('parentDashboard');
        } else if (user.type === 'admin') {
            showPage('adminPanel');
        }
        updateNavigation();
        await refreshUsersFromApi();
        try { showGreetingForUser(user); } catch(e) {}
    } catch (e) {
        alert('Invalid email or password');
    }
    
    return false;
}

async function childQuickLogin() {
    const username = ((document.getElementById('childLoginUsername') || {}).value || '').trim().toLowerCase();
    const pin = (document.getElementById('childLoginPin') || {}).value || '';
    if (!username || !pin) { alert('Enter username and PIN'); return; }
    try {
        const device = getDeviceInfo();
        const data = await apiPost(API_BASE + '/login', {
            mode: 'child',
            username: username,
            pin: pin.trim(),
            deviceType: device.type,
            browser: device.browser
        });
        const user = mapApiUser(data && data.user);
        if (!user) throw new Error('no_user');
        currentUser = user;
        try {
            localStorage.setItem('kidslearn_current', user.email || user.username || 'child');
            greetSessionId = Date.now();
        } catch(e) {}
        createLoginSession(user);
        alert('Welcome, ' + (user.firstName||'') + '!');
        if (user.type === 'child') {
            showPage('dashboard');
        } else if (user.type === 'parent') {
            showPage('parentDashboard');
        } else if (user.type === 'admin') {
            showPage('adminPanel');
        }
        updateNavigation();
        await refreshUsersFromApi();
        try { showGreetingForUser(user); } catch(e) {}
    } catch (e) {
        alert('Invalid username or PIN');
    }
}

// FIX 3: Add child account (parent only)
async function addChildAccount(event) {
    event.preventDefault();
    
    if (!currentUser || currentUser.type !== 'parent') {
        alert('Only parents can add child accounts');
        return false;
    }
    
    const formData = new FormData(event.target);
    const childData = Object.fromEntries(formData);
    
    // Validation
    if (!childData.firstName || !childData.lastName || !childData.username || !childData.pin || !childData.age) {
        alert('Please fill all fields');
        return false;
    }
    
    // Create child via backend API
    try {
        await apiPost(API_BASE + '/register', {
            // Child accounts do not use email/password
            email: '',
            password: '',
            firstName: (childData.firstName||'').trim(),
            lastName: (childData.lastName||'').trim(),
        type: 'child',
            age: parseInt(childData.age, 10),
            parentEmail: currentUser.email,
            username: ((childData.username||'').trim().toLowerCase()),
            pin: (childData.pin||'').trim()
        });
        await refreshUsersFromApi();
        alert('Child account created successfully! ' + childData.firstName + ' can now login.');
    event.target.reset();
    showPage('parentDashboard');
    } catch (e) {
        alert('Failed to create child account.');
    }
    return false;
}

// Load children list for parent
async function loadChildrenList() {
    if (!currentUser || currentUser.type !== 'parent') return;
    
    const childrenList = document.getElementById('childrenList');
    if (!childrenList) return;
    try {
        const data = await apiGet(API_BASE + '/parent/children?email=' + encodeURIComponent(currentUser.email));
        const children = (data.children || []);
    if (children.length === 0) {
        childrenList.innerHTML = '<p>No children registered yet. Click "Add New Child" to get started.</p>';
    } else {
            let html = '<div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:1rem;">';
            children.forEach(function(child){
                const name = (child.first_name||'') + ' ' + (child.last_name||'');
                const points = child.total_points || 0;
                const level = child.level || 1;
                const streak = child.streak || 0;
                const stats = child.stats || [];
                const rewards = child.rewards || [];
                html += '<div class="feature-card" style="text-align:left;">';
                html += '<div style="display:flex;align-items:center;gap:.75rem;margin-bottom:.5rem;">';
                html += '<img src="assets/games/avatar_child.png" alt="Child" style="width:44px;height:44px;border-radius:50%;object-fit:cover;">';
                html += '<div><div style="font-weight:800;">'+name+'</div><div style="color:#666;">Age: '+(child.age||'-')+'</div></div>';
                html += '</div>';
                html += '<div class="stats-grid" style="margin:.5rem 0 1rem;grid-template-columns:repeat(3,1fr);">';
                html +=   '<div class="stat-box points-box"><div style="font-size:1.1rem;">'+points+'</div><div>Points</div></div>';
                html +=   '<div class="stat-box level-box"><div style="font-size:1.1rem;">'+level+'</div><div>Level</div></div>';
                html +=   '<div class="stat-box streak-box"><div style="font-size:1.1rem;">'+streak+'</div><div>Streak</div></div>';
                html += '</div>';
                html += '<div style="font-weight:800;margin:.25rem 0 .5rem;">Game Progress</div>';
                if (stats.length === 0) {
                    html += '<div style="color:#666;">No gameplay recorded yet.</div>';
                } else {
                    stats.forEach(function(s){
                        var img = 'assets/games/placeholder.png';
                        if (s.game_type === 'math') img = 'assets/games/math.png';
                        else if (s.game_type === 'word') img = 'assets/games/word.png';
                        else if (s.game_type === 'memory') img = 'assets/games/memory.png';
                        else if (s.game_type === 'quiz') img = 'assets/games/quiz.png';
                        html += '<div style="display:flex;gap:.75rem;align-items:center;margin:.5rem 0;">';
                        html +=   '<img src="'+img+'" alt="'+s.game_type+'" style="width:56px;height:56px;border-radius:12px;object-fit:cover;">';
                        html +=   '<div style="flex:1;">';
                        html +=     '<div style="font-weight:800;text-transform:capitalize;">'+s.game_type+'</div>';
                        html +=     '<div style="font-size:.9rem;color:#666;">Plays: '+(s.plays||0)+' • Correct: '+(s.correct||0)+' • Wrong: '+(s.wrong||0)+'</div>';
                        html +=     '<div class="progress-bar" style="height:10px;margin:.4rem 0 0;">';
                        html +=       '<div class="progress" style="width:'+(s.progress_pct||0)+'%;"></div>';
                        html +=     '</div>';
                        html +=   '</div>';
            html += '</div>';
        });
                }
                if (rewards.length) {
                    html += '<div style="font-weight:800;margin:.75rem 0 .5rem;">Rewards</div>';
                    html += '<div style="display:flex;flex-wrap:wrap;gap:.5rem;">';
                    rewards.forEach(function(r){ html += '<span style="display:inline-flex;align-items:center;gap:.25rem;background:#fff7e6;border-radius:999px;padding:.25rem .6rem;font-weight:800;">'+(r.icon||'🏅')+' '+(r.title||'')+'</span>'; });
                    html += '</div>';
                }
                html += '</div>';
            });
            html += '</div>';
        childrenList.innerHTML = html;
        }
    } catch (e) {
        childrenList.innerHTML = '<p>Unable to load children right now.</p>';
    }
}

// FIX 1: Quiz system with answer tracking
function startQuiz(topic) {
    const quizData = {
        math: [
            {q: "What is 5 + 3?", options: ["6", "7", "8", "9"], correct: 2},
            {q: "What is 10 - 4?", options: ["5", "6", "7", "8"], correct: 1},
            {q: "What is 3 x 3?", options: ["6", "9", "12", "15"], correct: 1}
        ],
        science: [
            {q: "What color is the sky?", options: ["Red", "Blue", "Green", "Yellow"], correct: 1},
            {q: "How many legs does a spider have?", options: ["6", "8", "10", "12"], correct: 1}
        ]
    };
    
    currentQuiz = quizData[topic] || [];
    currentQuestionIndex = 0;
    quizScore = 0;
    gameState.answeredQuestions.clear(); // Reset answered questions
    
    document.getElementById('quizStart').style.display = 'none';
    document.getElementById('quizArea').style.display = 'block';
    
    showQuestion();
}

function showQuestion() {
    if (currentQuestionIndex >= currentQuiz.length) {
        showQuizResults();
        return;
    }
    
    const question = currentQuiz[currentQuestionIndex];
    document.getElementById('questionText').textContent = 'Question ' + (currentQuestionIndex + 1) + ': ' + question.q;
    
    const optionsContainer = document.getElementById('optionsContainer');
    optionsContainer.innerHTML = '';
    
    question.options.forEach((option, index) => {
        const optionDiv = document.createElement('div');
        optionDiv.className = 'option';
        optionDiv.textContent = option;
        optionDiv.onclick = function() { selectOption(index, optionDiv); };
        optionsContainer.appendChild(optionDiv);
    });
    
    document.getElementById('nextBtn').style.display = 'none';
}

function selectOption(selectedIndex, optionElement) {
    const questionId = 'q_' + currentQuestionIndex;
    
    // FIX 1: Check if already answered
    if (gameState.answeredQuestions.has(questionId)) {
        alert('You already answered this question! Click "Next Question" to continue.');
        return;
    }
    
    // Mark as answered
    gameState.answeredQuestions.add(questionId);
    
    // Disable all options
    document.querySelectorAll('.option').forEach(opt => {
        opt.classList.add('disabled');
    });
    
    const question = currentQuiz[currentQuestionIndex];
    if (selectedIndex === question.correct) {
        quizScore++;
        optionElement.classList.add('correct');
        // Award points via backend
        if (currentUser && currentUser.type === 'child') {
            awardPoints(10);
        }
        playSfx('correct');
        trackGameProgress({ game: 'quiz', plays: 1, correct: 1, bestStreak: quizScore });
    } else {
        optionElement.classList.add('incorrect');
        // Show correct answer
        document.querySelectorAll('.option')[question.correct].classList.add('correct');
        playSfx('wrong');
        trackGameProgress({ game: 'quiz', plays: 1, wrong: 1, bestStreak: quizScore });
    }
    
    document.getElementById('nextBtn').style.display = 'block';
}

function nextQuestion() {
    currentQuestionIndex++;
    showQuestion();
    playSfx('click');
}

function showQuizResults() {
    const percentage = Math.round((quizScore / currentQuiz.length) * 100);
    
    document.getElementById('quizResult').innerHTML = 
        '<div style="text-align: center; padding: 2rem; background: white; border-radius: 15px;">' +
        '<h3>Quiz Complete!</h3>' +
        '<p style="font-size: 1.5rem; margin: 1rem;">Score: ' + quizScore + '/' + currentQuiz.length + ' (' + percentage + '%)</p>' +
        '<button class="btn" onclick="restartQuiz()" style="max-width: 200px;">Try Another Quiz</button>' +
        '</div>';
    
    document.getElementById('questionText').style.display = 'none';
    document.getElementById('optionsContainer').style.display = 'none';
    document.getElementById('nextBtn').style.display = 'none';

    // Confetti celebration
    launchConfetti(60, 1600);
    playSfx('confetti');
    kikoReact('good');
}

function restartQuiz() {
    document.getElementById('quizStart').style.display = 'block';
    document.getElementById('quizArea').style.display = 'none';
    document.getElementById('questionText').style.display = 'block';
    document.getElementById('optionsContainer').style.display = 'block';
    document.getElementById('quizResult').innerHTML = '';
    playSfx('click');
}

// Admin functions
function showAdminTab(arg1, arg2) {
    // Support both showAdminTab('users') and showAdminTab(event, 'users')
    const isEventObject = arg1 && typeof arg1 === 'object' && 'target' in arg1;
    const evt = isEventObject ? arg1 : null;
    const tabName = arg2 || (!isEventObject && typeof arg1 === 'string' ? arg1 : null);
    if (!tabName) return;

    document.querySelectorAll('.admin-content').forEach(content => content.style.display = 'none');
    document.querySelectorAll('.tab-btn').forEach(btn => btn.classList.remove('active'));

    const contentId = 'admin' + tabName.charAt(0).toUpperCase() + tabName.slice(1);
    const content = document.getElementById(contentId);
    if (content) content.style.display = 'block';

    if (evt && evt.target) evt.target.classList.add('active');

    if (tabName === 'sessions') {
        loadSessionsSummary();
    } else if (tabName === 'analytics') {
        loadAdminAnalytics();
    } else if (tabName === 'users') {
        loadUsersSummary();
    } else if (tabName === 'games') {
        loadAdminGames();
    } else if (tabName === 'moderation') {
        loadBannedEmails();
    } else if (tabName === 'gamereports') {
        loadGameReports();
    } else if (tabName === 'reports') {
        loadReportsSummary();
    }
}

async function loadUsersSummary() {
    const body = document.getElementById('usersSummaryBody');
    const top = document.getElementById('topPlayers');
    if (!body) return;
    body.innerHTML = '';
    if (top) top.innerHTML = '';
    try {
        const data = await apiGet(API_BASE + '/admin/stats');
        const rows = [
            { label: 'Children', value: (data.members && data.members.child) || 0 },
            { label: 'Parents', value: (data.members && data.members.parent) || 0 },
            { label: 'Admins', value: (data.members && data.members.admin) || 0 },
            { label: 'Avg. Points (Children)', value: (data.avgChildPoints || 0) }
        ];
        rows.forEach(r => {
            const tr = body.insertRow();
            tr.innerHTML = '<td>' + r.label + '</td><td>' + r.value + '</td>';
        });
        if (top && data.topPlayers) {
            data.topPlayers.forEach(p => {
                const chip = document.createElement('div');
                chip.style.display = 'inline-flex';
                chip.style.alignItems = 'center';
                chip.style.gap = '.4rem';
                chip.style.borderRadius = '999px';
                chip.style.padding = '.25rem .6rem';
                chip.style.background = '#f8f9fa';
                chip.style.border = '1px solid #eee';
                chip.innerHTML = '<span style="font-weight:800;">' + (p.name || 'Player') + '</span> – ' + (p.points||0) + ' pts';
                top.appendChild(chip);
            });
        }
    } catch (e) {
        const tr = document.createElement('tr'); tr.innerHTML = '<td colspan="2">Failed to load users summary</td>'; body.appendChild(tr);
    }
}

// FIX 2: Load login sessions table
async function loadSessionsSummary() {
    const body = document.getElementById('sessionsSummaryBody');
    if (!body) return;
    body.innerHTML = '';
    try {
        const data = await apiGet(API_BASE + '/sessions/summary');
        const rows = [
            { label: 'Total Logins Today', value: data.loginsToday || 0 },
            { label: 'Active Users (7 Days)', value: data.activeUsers7d || 0 },
            { label: 'Most Used Device', value: data.topDevice || 'Unknown' },
            { label: 'Most Used Browser', value: data.topBrowser || 'Unknown' }
        ];
        rows.forEach(r => {
            const tr = body.insertRow();
            tr.innerHTML = '<td>' + r.label + '</td><td>' + r.value + '</td>';
        });
    } catch (e) {
        const tr = document.createElement('tr');
        tr.innerHTML = '<td colspan="2">Failed to load session summary</td>';
        body.appendChild(tr);
    }
}

// Admin: Games management
async function loadAdminGames() {
    const tbody = document.getElementById('adminGamesTableBody');
    if (!tbody) return;
    tbody.innerHTML = '';
    try {
        const data = await apiGet(API_BASE + '/games');
        database.games = data.games || [];
        (database.games).forEach((g, idx) => {
        const row = tbody.insertRow();
        row.innerHTML =
                '<td>' + (g.id || (idx + 1)) + '</td>' +
            '<td>' + (g.name || '') + '</td>' +
            '<td>' + (g.type || '') + '</td>' +
            '<td>' + (g.points || 0) + '</td>' +
                '<td>' + (g.players || 0) + '</td>' +
                '<td>' + (g.total_minutes || 0) + '</td>' +
                '<td><button onclick="adminRemoveGame(' + (g.id||'') + ')">Remove</button></td>';
    });
    } catch (e) {
        tbody.innerHTML = '<tr><td colspan="7">Failed to load games</td></tr>';
    }
}

// Admin analytics loader
async function loadAdminAnalytics() {
    try {
        const data = await apiGet(API_BASE + '/admin/stats');
        const children = (data.members && data.members.child) || 0;
        const parents = (data.members && data.members.parent) || 0;
        const admins = (data.members && data.members.admin) || 0;
        const totalSec = data.totalGameSeconds || 0;
        const totalPlays = data.totalGamesPlayed || 0;
        const elC = document.getElementById('statChildren'); if (elC) elC.textContent = children;
        const elP = document.getElementById('statParents'); if (elP) elP.textContent = parents;
        const elA = document.getElementById('statAdmins'); if (elA) elA.textContent = admins;
        // Render visits chart using Chart.js
        const canvas = document.getElementById('visitsChart');
        if (canvas && window.Chart) {
            try { if (window.__visitsChart) { window.__visitsChart.destroy(); } } catch(e) {}
            const series = (data.visits7 || []);
            const labels = series.map(v => v.date.slice(5));
            const values = series.map(v => v.count);
            window.__visitsChart = new Chart(canvas, {
                type: 'bar',
                data: {
                    labels: labels,
                    datasets: [{
                        label: 'Visits',
                        data: values,
                        backgroundColor: '#118ab2'
                    }]
                },
                options: {
                    responsive: true,
                    plugins: {
                        title: { display: true, text: 'Visits (7 Days)', font: { size: 18, weight: 'bold' } },
                        legend: { display: false },
                        tooltip: { callbacks: { label: (ctx) => 'Visits: ' + ctx.parsed.y } },
                        datalabels: false
                    },
                    scales: {
                        y: { beginAtZero: true, title: { display: true, text: 'Number of Visits' } },
                        x: { title: { display: true, text: 'Date' } }
                    }
                }
            });
        }
        // Update visit summary chips
        const sumV = document.getElementById('sumVisits'); if (sumV) sumV.textContent = data.totalVisits7d || 0;
        const sumC = document.getElementById('sumChildren'); if (sumC) sumC.textContent = (data.activeByType7d && data.activeByType7d.child) || 0;
        const sumP = document.getElementById('sumParents'); if (sumP) sumP.textContent = (data.activeByType7d && data.activeByType7d.parent) || 0;
        const t = document.getElementById('totalGameTime');
        if (t) {
            const hrs = Math.floor(totalSec / 3600);
            const mins = Math.floor((totalSec % 3600) / 60);
            const secs = totalSec % 60;
            t.textContent = hrs + 'h ' + mins + 'm ' + secs + 's';
        }
        const tp = document.getElementById('totalGamesPlayed');
        if (tp) tp.textContent = totalPlays;

        // Render pie-like chips (no external lib): math, word, memory, quiz
        const pie = document.getElementById('timeByGamePie');
        if (pie) {
            pie.innerHTML = '';
            const map = data.timeByGame || {};
            const items = [
                { key: 'math',   label: 'Math',   color: '#00BFFF' },
                { key: 'word',   label: 'Word',   color: '#32CD32' },
                { key: 'memory', label: 'Memory', color: '#FF7F50' },
                { key: 'quiz',   label: 'Quiz',   color: '#9C27B0' }
            ];
            const sum = items.reduce((acc,i)=> acc + (map[i.key]||0), 0) || 1;
            items.forEach(i => {
                const val = map[i.key] || 0;
                const pct = Math.round((val / sum) * 100);
                const chip = document.createElement('div');
                chip.style.display = 'inline-flex';
                chip.style.alignItems = 'center';
                chip.style.gap = '.4rem';
                chip.style.borderRadius = '999px';
                chip.style.padding = '.25rem .6rem';
                chip.style.background = '#f8f9fa';
                chip.style.border = '1px solid #eee';
                chip.innerHTML = '<span style="display:inline-block;width:10px;height:10px;border-radius:50%;background:'+i.color+';"></span>'+
                    '<span style="font-weight:800;">'+i.label+':</span> '+pct+'%';
                pie.appendChild(chip);
            });
        }
    } catch(e) {
        const t = document.getElementById('totalGameTime');
        if (t) t.textContent = 'Unavailable';
    }
}

async function addAdminGame(event) {
    event.preventDefault();
    if (!currentUser || currentUser.type !== 'admin') { alert('Admins only'); return false; }
    const name = document.getElementById('gameName').value.trim();
    const type = document.getElementById('gameType').value;
    const points = parseInt(document.getElementById('gamePoints').value, 10) || 0;
    const linkEl = document.getElementById('gameLink');
    const link = linkEl ? linkEl.value.trim() : '';
    const desc = document.getElementById('gameDesc').value.trim();
    if (!name || !type) { alert('Please fill required fields'); return false; }
    try {
        const payload = { name, type, points, desc };
        if (link) payload.link = link;
        await apiPost(API_BASE + '/games', payload);
        await loadAdminGames();
    event.target.reset();
    alert('Game added');
    } catch (e) {
        alert('Failed to add game');
    }
    return false;
}

async function adminRemoveGame(idOrIndex) {
    if (!currentUser || currentUser.type !== 'admin') { alert('Admins only'); return; }
    let id = idOrIndex;
    if (!Number.isInteger(id) && database.games && database.games[idOrIndex]) {
        id = database.games[idOrIndex].id;
    }
    if (!id) return;
    try {
        await fetch(API_BASE + '/games/' + id, { method: 'DELETE' });
        await loadAdminGames();
    } catch (e) {
        alert('Failed to remove game');
    }
}

// Admin: Game reports
async function loadGameReports() {
    const tbody = document.getElementById('gameReportsBody');
    if (!tbody) return;
    tbody.innerHTML = '';
    try {
        const data = await apiGet(API_BASE + '/admin/game-reports');
        (data.reports || []).forEach(r => {
            const tr = tbody.insertRow();
            tr.innerHTML = '<td>' + (r.game||'-') + '</td>' +
                '<td>' + (r.players||0) + '</td>' +
                '<td>' + (r.avgScore||0) + '%</td>' +
                '<td>' + (r.totalMinutes||0) + '</td>' +
                '<td>' + (r.totalPlays||0) + '</td>';
        });
    } catch (e) {
        tbody.innerHTML = '<tr><td colspan="5">Failed to load game reports</td></tr>';
    }
}

// Admin: High-level reports summary
async function loadReportsSummary() {
    const body = document.getElementById('reportsSummaryBody');
    if (!body) return;
    body.innerHTML = '';
    try {
        const data = await apiGet(API_BASE + '/admin/overview');
        const rows = [
            { label: 'Total Registered Users', value: data.totalUsers || 0 },
            { label: 'Active Children (7 Days)', value: data.activeChildren7d || 0 },
            { label: 'Active Parents (7 Days)', value: data.activeParents7d || 0 },
            { label: 'Total Play Sessions', value: data.totalPlaySessions || 0 },
            { label: 'Avg. Play Time per Child', value: (data.avgPlayTimePerChildMin||0) + ' mins' }
        ];
        rows.forEach(r => {
            const tr = body.insertRow();
            tr.innerHTML = '<td>' + r.label + '</td><td>' + r.value + '</td>';
        });
    } catch (e) {
        const tr = document.createElement('tr'); tr.innerHTML = '<td colspan="2">Failed to load reports</td>'; body.appendChild(tr);
    }
}

// Admin: Moderation
async function banEmail(event) {
    event.preventDefault();
    if (!currentUser || currentUser.type !== 'admin') { alert('Admins only'); return false; }
    const email = (document.getElementById('banEmailInput').value || '').trim().toLowerCase();
    if (!email || !email.includes('@')) { alert('Enter a valid email'); return false; }
    try {
        await apiPost(API_BASE + '/mod/ban', { email });
        await loadBannedEmails();
    event.target.reset();
    } catch (e) {
        alert('Failed to ban');
    }
    return false;
}

async function loadBannedEmails() {
    const tbody = document.getElementById('bannedEmailsBody');
    if (!tbody) return;
    tbody.innerHTML = '';
    try {
        const data = await apiGet(API_BASE + '/mod/banned');
        (data.banned || []).forEach((row) => {
            const tr = tbody.insertRow();
            tr.innerHTML = '<td>' + row.email + '</td>' +
                '<td><button onclick="unbanEmail(\'' + row.email + '\')">Unban</button></td>';
        });
    } catch (e) {
        tbody.innerHTML = '<tr><td colspan="2">Failed to load list</td></tr>';
    }
}

async function unbanEmail(email) {
    if (!currentUser || currentUser.type !== 'admin') { alert('Admins only'); return; }
    try {
        await apiPost(API_BASE + '/mod/unban', { email });
        await loadBannedEmails();
    } catch (e) {
        alert('Failed to unban');
    }
}

function adminDeleteUser(event) {
    event.preventDefault();
    if (!currentUser || currentUser.type !== 'admin') { alert('Admins only'); return false; }
    const email = (document.getElementById('deleteUserEmail').value || '').trim().toLowerCase();
    const idx = database.users.findIndex(u => u.email === email);
    if (idx === -1) { alert('User not found'); return false; }
    database.users.splice(idx, 1);
    saveToLocalStorage();
    loadUserTable();
    alert('User deleted');
    return false;
}

async function endSessionsByEmail(event) {
    event.preventDefault();
    if (!currentUser || currentUser.type !== 'admin') { alert('Admins only'); return false; }
    const email = (document.getElementById('endSessionsEmail').value || '').trim().toLowerCase();
    try {
        await apiPost(API_BASE + '/mod/end-sessions', { email });
        await loadSessionsTable();
    alert('Sessions ended for ' + email);
    } catch (e) {
        alert('Failed to end sessions');
    }
    return false;
}

// Quick login
function quickLogin(userType) {
    const accounts = {
        'child': { email: 'child@demo.com', password: 'demo123' },
        'parent': { email: 'parent@demo.com', password: 'parent123' },
        'admin': { email: 'admin@demo.com', password: 'admin123' }
    };
    
    const account = accounts[userType];
    if (account) {
        document.getElementById('loginEmail').value = account.email;
        document.getElementById('loginPassword').value = account.password;
    }
}

// Logout
function logout() {
    currentUser = null;
    gameState.answeredQuestions.clear();
    updateNavigation();
    showPage('home');
    alert('You have been logged out');
    try {
        localStorage.removeItem('kidslearn_current');
        // Reset greet session so the next login greets again
        greetSessionId = 0;
    } catch(e) {}
}

// Initialize on page load
document.addEventListener('DOMContentLoaded', function() {
    console.log('Initializing KidsLearn...');
    initAudio();
    initializeDemoData();
    updateNavigation();
    
    // Load analytics defaults for admin if panel is visible
    // Restore session
    try {
        const last = localStorage.getItem('kidslearn_current');
        if (last) {
            const user = (database.users || []).find(u => u.email === last);
            if (user) {
                currentUser = user;
                updateNavigation();
            }
        }
    } catch(e) {}
    animateCounter('displayPoints');
    animateCounter('displayStreak');
    animateCounter('displayLevel');
    
    console.log('Platform ready with all fixes!');
    console.log('FIX 1: Quiz questions can only be answered once');
    console.log('FIX 2: Admin can monitor login sessions');
    console.log('FIX 3: Parents have dedicated Add Child page');
});

// ==========================
// Greeting overlay utilities
// ==========================
function ensureGreetLayer() {
    let layer = document.getElementById('greetLayer');
    if (layer) return layer;
    layer = document.createElement('div');
    layer.id = 'greetLayer';
    layer.className = 'greet-layer';
    layer.innerHTML = (
        '<div class="greet-inner">' +
            '<div class="greet-kiko"><div class="mascot-face"><div class="mascot-mouth"></div></div></div>' +
            '<div class="greet-bubble">' +
                '<div id="greetText">Welcome!</div>' +
                '<div class="greet-cta" id="greetCtas"></div>' +
            '</div>' +
        '</div>'
    );
    document.body.appendChild(layer);
    return layer;
}

function speakText(text) {
    if (!ENABLE_TTS) return false;
    try {
        // If server-side TTS is configured, prefer fetching real human-like audio
        if (typeof fetch === 'function') {
            // Try server TTS endpoint; if not configured it returns 503 quickly
            stopAllAudio();
            return fetch('api/tts', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ text })
            }).then(async (res) => {
                if (res.ok && res.headers.get('Content-Type') && res.headers.get('Content-Type').includes('audio')) {
                    const blob = await res.blob();
                    const url = URL.createObjectURL(blob);
                    const audio = new Audio();
                    audio.preload = 'auto';
                    audio.src = url;
                    audio.oncanplaythrough = () => { audio.play().catch(()=>{}); };
                    audio.onended = () => { try { URL.revokeObjectURL(url); } catch(e) {} };
                    currentTtsAudio = audio;
                    audio.load();
                    return true;
                }
                // Fallback to client TTS
                return clientSpeak(text);
            }).catch(() => clientSpeak(text));
        }
        return clientSpeak(text);
    } catch (e) {}
    return false;
}

function getPreferredVoice() {
    try {
        const voices = window.speechSynthesis.getVoices();
        return voices.find(v => /(neural|natural|wave|premium|Jenny|Guy|Aria|Emma|Amy|Google US English|Microsoft)/i.test(v.name))
            || voices.find(v => /female|child|kids/i.test(v.name))
            || voices.find(v => /en-US|en-GB|en/i.test(v.lang))
            || null;
    } catch(e) { return null; }
}

function clientSpeak(text) {
    if (!ENABLE_TTS) return false;
    try {
        if (!('speechSynthesis' in window)) return false;
        const synth = window.speechSynthesis;
        synth.cancel();
        const voice = getPreferredVoice();
        // Split into short sentences to reduce glitching
        const parts = String(text).split(/([.!?])\s+/).reduce((acc, cur, i, arr) => {
            if (i % 2 === 0) {
                const sent = cur + (arr[i+1] || '');
                if (sent.trim()) acc.push(sent.trim());
            }
            return acc;
        }, []);
        let idx = 0;
        const speakNext = () => {
            if (idx >= parts.length) { isSpeaking = false; return; }
            const utter = new SpeechSynthesisUtterance(parts[idx++]);
            if (voice) utter.voice = voice;
            utter.rate = 0.9;
            utter.pitch = 1.0;
            utter.volume = 1.0;
            utter.onend = () => setTimeout(speakNext, 120);
            utter.onerror = () => setTimeout(speakNext, 120);
            isSpeaking = true;
            synth.speak(utter);
        };
        speakNext();
        return true;
    } catch (e) { return false; }
}

function showGreetingForUser(user) {
    if (!user) return;
    const layer = ensureGreetLayer();
    const textEl = document.getElementById('greetText');
    const ctasEl = document.getElementById('greetCtas');
    if (!textEl || !ctasEl) return;

    // Compose message per role
    let message = '';
    if (user.type === 'child') {
        message = `Hi ${user.firstName}! I'm Kiko. Let's play games, take fun quizzes, and earn stars!`;
        ctasEl.innerHTML = '' +
            '<button class="greet-btn" onclick="showPage(\'games\'); document.getElementById(\'greetLayer\').style.display=\'none\'">🎮 Play Games</button>' +
            '<button class="greet-btn" onclick="showPage(\'quiz\'); document.getElementById(\'greetLayer\').style.display=\'none\'">🧠 Start Quiz</button>' +
            (ENABLE_TTS ? '<button class="greet-btn greet-sound" id="greetSpeakBtn">🔊 Listen</button>' : '') +
            '<button class="greet-btn" onclick="document.getElementById(\'greetLayer\').style.display=\'none\'">Close</button>';
    } else if (user.type === 'parent') {
        message = `Hi ${user.firstName}! I'm Kiko. You can view progress, add a child, and guide learning.`;
        ctasEl.innerHTML = '' +
            '<button class="greet-btn" onclick="showPage(\'parentDashboard\'); document.getElementById(\'greetLayer\').style.display=\'none\'">📊 Parent Dashboard</button>' +
            '<button class="greet-btn" onclick="showPage(\'addChild\'); document.getElementById(\'greetLayer\').style.display=\'none\'">➕ Add Child</button>' +
            (ENABLE_TTS ? '<button class="greet-btn greet-sound" id="greetSpeakBtn">🔊 Listen</button>' : '') +
            '<button class="greet-btn" onclick="document.getElementById(\'greetLayer\').style.display=\'none\'">Close</button>';
    } else {
        message = `Hi ${user.firstName}! Welcome back.`;
        ctasEl.innerHTML = '' +
            (ENABLE_TTS ? '<button class="greet-btn greet-sound" id="greetSpeakBtn">🔊 Listen</button>' : '') +
            '<button class="greet-btn" onclick="document.getElementById(\'greetLayer\').style.display=\'none\'">Close</button>';
    }
    textEl.textContent = message;
    layer.classList.add('show');
    layer.style.display = 'flex';
    try {
        var gk = document.querySelector('.greet-kiko');
        if (gk) {
            gk.classList.remove('dance');
            // pop in first
            gk.classList.add('pop-anim');
            playSfx('kikoPop');
            setTimeout(function(){
                gk.classList.remove('pop-anim');
                gk.classList.add('wave');
                playSfx('kikoWave');
                setTimeout(function(){ gk.classList.remove('wave'); gk.classList.add('dance'); }, 1600);
            }, 280);
        }
    } catch(e) {}

    // Bind speak button
    setTimeout(function() {
        const btn = document.getElementById('greetSpeakBtn');
        if (btn) {
            btn.onclick = function() { playSfx('click'); speakText(message); };
        }
    }, 0);

    // Auto-speak softly only when TTS is enabled
    // Ensure voices are loaded before speaking to reduce glitches
    if (ENABLE_TTS && ('speechSynthesis' in window)) {
        let spoke = false;
        const trySpeak = () => { if (!spoke) { spoke = speakText(message); } };
        const voices = window.speechSynthesis.getVoices();
        if (voices && voices.length) {
            // Play a soft sting then speak for a friendly entrance (Duolingo-like)
            playSfx('sting');
            setTimeout(trySpeak, 220);
        } else {
            window.speechSynthesis.onvoiceschanged = () => { playSfx('sting'); setTimeout(trySpeak, 220); };
            setTimeout(() => { playSfx('sting'); trySpeak(); }, 900);
        }
    }

    // Auto-hide after 8 seconds
    setTimeout(function(){
        if (document.getElementById('greetLayer')) {
            document.getElementById('greetLayer').style.display = 'none';
        }
    }, 8000);
}

// Simple confetti generator
function launchConfetti(count, durationMs) {
    const colors = ['#ff6b6b','#ffd166','#06d6a0','#118ab2','#9d4edd','#ff9f1c'];
    for (let i = 0; i < count; i++) {
        const piece = document.createElement('div');
        piece.className = 'confetti-piece';
        piece.style.left = Math.random() * 100 + 'vw';
        piece.style.background = colors[Math.floor(Math.random() * colors.length)];
        piece.style.animationDuration = (1.2 + Math.random() * 0.9) + 's';
        piece.style.transform = 'rotate(' + (Math.random()*360) + 'deg)';
        document.body.appendChild(piece);
        setTimeout(() => piece.remove(), durationMs);
    }
}

// Counter animation for stats
function animateCounter(elementId) {
    const el = document.getElementById(elementId);
    if (!el) return;
    const target = parseInt(el.textContent || '0', 10);
    if (!target || target <= 0) return;
    let current = 0;
    const duration = 700;
    const start = performance.now();
    function step(now) {
        const progress = Math.min(1, (now - start) / duration);
        current = Math.floor(target * progress);
        el.textContent = current;
        if (progress < 1) requestAnimationFrame(step);
    }
    requestAnimationFrame(step);
}


