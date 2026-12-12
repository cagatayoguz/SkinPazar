document.addEventListener("change", event => {
    const select = event.target.closest("select[data-auto-submit]");
    if (select?.form) {
        select.form.requestSubmit();
    }
});

document.addEventListener("submit", event => {
    const message = event.target.dataset.confirm;
    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});

const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

// Başarı bildirimleri birkaç saniye sonra kendiliğinden kaybolur.
document.querySelectorAll("[data-toast]").forEach(toast => {
    setTimeout(() => {
        toast.classList.add("hide");
        toast.addEventListener("transitionend", () => toast.remove(), { once: true });
    }, 4500);
});

// SQL konsolunda Ctrl/Cmd + Enter ile çalıştır.
document.querySelectorAll("textarea[data-submit-shortcut]").forEach(area => {
    area.addEventListener("keydown", event => {
        if (event.key === "Enter" && (event.ctrlKey || event.metaKey)) {
            event.preventDefault();
            area.form?.requestSubmit();
        }
        if (event.key === "Tab" && !event.shiftKey) {
            event.preventDefault();
            area.setRangeText("    ", area.selectionStart, area.selectionEnd, "end");
        }
    });
});

// Pazar özetindeki sayılar sıfırdan yukarı sayar.
if (!reducedMotion) {
    const format = new Intl.NumberFormat("tr-TR");
    document.querySelectorAll("[data-count]").forEach(element => {
        const target = Number(element.dataset.count);
        if (!Number.isFinite(target) || target <= 0) {
            return;
        }
        const start = performance.now();
        const duration = 900;
        const step = now => {
            const progress = Math.min((now - start) / duration, 1);
            const eased = 1 - Math.pow(1 - progress, 3);
            element.textContent = format.format(Math.round(target * eased));
            if (progress < 1) {
                requestAnimationFrame(step);
            }
        };
        requestAnimationFrame(step);
    });
}

// Kasa açılışı: eşya veritabanında zaten seçildi; makara yalnızca onu gösterir.
const opening = document.querySelector(".opening[data-winner]");
if (opening) {
    const reel = opening.querySelector(".reel");
    const title = opening.querySelector(".spin-title");
    const winnerIndex = Number(opening.dataset.winner);
    const rarity = Number(opening.dataset.rarity);

    const finish = () => {
        opening.classList.remove("spinning");
        opening.classList.add("done");
        if (title) {
            title.textContent = "Kasa açıldı!";
        }
        if (rarity >= 5 && !reducedMotion) {
            confetti(rarity >= 7 ? 90 : 50);
        }
    };

    const items = reel?.querySelectorAll(".reel-item");
    if (!reel || !items || items.length <= winnerIndex || reducedMotion) {
        if (reel && items && items.length > winnerIndex) {
            const item = items[winnerIndex];
            reel.style.transform = `translateX(${-(item.offsetLeft - reel.firstElementChild.offsetLeft + item.offsetWidth / 2)}px)`;
        }
        finish();
    } else {
        opening.classList.add("spinning");
        const item = items[winnerIndex];
        const offset = item.offsetLeft - items[0].offsetLeft + item.offsetWidth / 2;
        const jitter = (Math.random() - 0.5) * (item.offsetWidth - 30);
        requestAnimationFrame(() => {
            reel.style.transition = "transform 6.2s cubic-bezier(.08, .72, .16, 1)";
            reel.style.transform = `translateX(${-(offset + jitter)}px)`;
        });
        reel.addEventListener("transitionend", () => {
            reel.style.transition = "transform .45s ease-out";
            reel.style.transform = `translateX(${-offset}px)`;
            setTimeout(finish, 420);
        }, { once: true });
    }
}

function confetti(count) {
    const colors = ["#cab4ff", "#8ce5bc", "#e4ae39", "#ff6f98", "#4b69ff", "#eb4b4b"];
    for (let i = 0; i < count; i++) {
        const piece = document.createElement("span");
        piece.className = "confetti";
        piece.style.left = `${Math.random() * 100}vw`;
        piece.style.background = colors[i % colors.length];
        piece.style.setProperty("--dx", `${(Math.random() - 0.5) * 240}px`);
        piece.style.setProperty("--rot", `${Math.random() * 900 - 450}deg`);
        piece.style.animationDuration = `${2.2 + Math.random() * 2}s`;
        piece.style.animationDelay = `${Math.random() * 0.4}s`;
        document.body.appendChild(piece);
        piece.addEventListener("animationend", () => piece.remove());
    }
}

// Kasa düzenleme: ağırlık değişince çıkma olasılıklarını anında yeniden hesapla.
const weightInputs = [...document.querySelectorAll(".weight-input")];
if (weightInputs.length) {
    const update = () => {
        const values = weightInputs.map(input => Math.max(0, Number(input.value) || 0));
        const total = values.reduce((sum, value) => sum + value, 0);
        weightInputs.forEach((input, index) => {
            const cell = input.closest("tr")?.querySelector(".chance-cell");
            if (cell) {
                cell.textContent = total > 0 && values[index] > 0
                    ? "%" + (100 * values[index] / total).toLocaleString("tr-TR", { maximumFractionDigits: 2 })
                    : "—";
            }
        });
    };
    weightInputs.forEach(input => input.addEventListener("input", update));
}
