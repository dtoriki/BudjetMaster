// Рисунок «Поток»: слева к кругу стекаются доходы, справа из него расходятся расходы.

const STRIP_QUERY = '(max-width: 900px)';
const REDUCED_MOTION_QUERY = '(prefers-reduced-motion: reduce)';
const THEME_ATTRIBUTE = 'data-janus-theme';
const MIN_FRAME_INTERVAL = 15;
const TIME_OFFSET = 40;
const SEED = 7;
const FULL_CIRCLE = Math.PI * 2;

/** Запускает рисунок на холсте. Возвращает объект с методом dispose, который его останавливает. */
export function start(canvas) {
    const context = canvas.getContext('2d');
    const background = document.createElement('canvas');
    const strip = window.matchMedia(STRIP_QUERY);
    const reducedMotion = window.matchMedia(REDUCED_MOTION_QUERY);

    let colors;
    let scene = null;
    let scale = 1;
    let frame = 0;
    let lastPaint = 0;

    function rebuild() {
        const width = canvas.clientWidth;
        const height = canvas.clientHeight;

        if (width === 0 || height === 0) {
            scene = null;
            return;
        }

        scale = Math.min(2, Math.max(1, window.devicePixelRatio || 1));
        canvas.width = background.width = Math.round(width * scale);
        canvas.height = background.height = Math.round(height * scale);
        scene = createScene(width, height, strip.matches);
        recolor();
    }

    function recolor() {
        colors = readColors(canvas);

        if (scene) {
            const target = background.getContext('2d');
            target.setTransform(scale, 0, 0, scale, 0, 0);
            paintBackground(target, scene, colors);
            paint(reducedMotion.matches ? 0 : performance.now());
        }
    }

    function paint(time) {
        context.setTransform(1, 0, 0, 1, 0, 0);
        context.drawImage(background, 0, 0);
        context.setTransform(scale, 0, 0, scale, 0, 0);
        paintFrame(context, scene, colors, time / 1000 + TIME_OFFSET);
    }

    function tick(time) {
        if (scene && time - lastPaint > MIN_FRAME_INTERVAL) {
            lastPaint = time;
            paint(time);
        }

        frame = requestAnimationFrame(tick);
    }

    function updateMotion() {
        cancelAnimationFrame(frame);

        if (document.hidden) {
            return;
        }

        if (!reducedMotion.matches) {
            frame = requestAnimationFrame(tick);
        } else if (scene) {
            paint(0);
        }
    }

    const resizeObserver = new ResizeObserver(rebuild);
    const themeObserver = new MutationObserver(recolor);

    resizeObserver.observe(canvas);
    themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: [THEME_ATTRIBUTE] });
    strip.addEventListener('change', rebuild);
    reducedMotion.addEventListener('change', updateMotion);
    document.addEventListener('visibilitychange', updateMotion);

    rebuild();
    updateMotion();

    return {
        dispose() {
            cancelAnimationFrame(frame);
            resizeObserver.disconnect();
            themeObserver.disconnect();
            strip.removeEventListener('change', rebuild);
            reducedMotion.removeEventListener('change', updateMotion);
            document.removeEventListener('visibilitychange', updateMotion);
        },
    };
}

function readColors(element) {
    const style = getComputedStyle(element);
    const read = name => style.getPropertyValue(name).trim();

    return {
        background: read('--janus-background'),
        backgroundGlow: read('--janus-background-glow'),
        ins: parseHex(read('--janus-flow-ins')),
        outs: parseHex(read('--janus-flow-outs')),
        core: parseHex(read('--janus-flow-core')),
        glow: read('--janus-flow-glow') === '1',
    };
}

function parseHex(value) {
    const number = parseInt(value.slice(1), 16);

    return [(number >> 16) & 255, (number >> 8) & 255, number & 255];
}

function rgba(color, alpha) {
    return `rgba(${color[0]}, ${color[1]}, ${color[2]}, ${alpha})`;
}

// Одинаковое начальное число даёт одинаковый рисунок при каждом открытии и изменении размера.
function createRandom(seed) {
    let state = seed;

    return () => {
        state = (state * 16807) % 2147483647;

        return state / 2147483647;
    };
}

function createScene(width, height, isStrip) {
    const random = createRandom(SEED);
    const cx = isStrip ? width / 2 : width * .345;
    const cy = isStrip ? height * .47 : height * .5;
    const radius = isStrip ? 52 : Math.min(118, height * .135);
    const right = isStrip ? width + 20 : width * .72;

    const insCount = isStrip ? 11 : 19;
    const ins = [];
    for (let i = 0; i < insCount; i++) {
        const u = i / (insCount - 1) * 2 - 1;
        ins.push([
            -20, cy + u * height * .56,
            cx * .42, cy + u * height * (.44 + .06 * random()),
            cx - radius * 3.2, cy + u * radius * .62,
            cx - radius * 1.02, cy + u * radius * .62,
        ]);
    }

    // Линии расходов сдвинуты вниз, чтобы название над карточкой оставалось на чистом фоне.
    const outsCount = isStrip ? 5 : 7;
    const outsShift = isStrip ? 0 : 65;
    const outsSpread = isStrip ? height * .36 : 158;
    const step = (right - cx) * .36;
    const outs = [];
    for (let i = 0; i < outsCount; i++) {
        const u = i / (outsCount - 1) * 2 - 1;
        const y = cy + outsShift + u * outsSpread;
        outs.push([
            cx + radius * 1.02, cy + u * radius * .62,
            cx + radius * 1.02 + step * .55, cy + u * radius * .62,
            cx + step * (isStrip ? .62 : 1.1), y,
            cx + radius + step * (isStrip ? 1.12 : 1.5), y,
        ]);
    }

    const particles = [];
    for (let i = 0; i < (isStrip ? 70 : 190); i++) {
        particles.push({
            line: Math.floor(random() * insCount),
            start: random(),
            speed: .035 + .05 * random(),
            offset: random() * 2 - 1,
            radius: 1.3 + random() * (isStrip ? 1.8 : 3.1),
            alpha: .35 + .65 * random(),
        });
    }

    return { width, height, isStrip, cx, cy, radius, right, ins, outs, particles };
}

function pointAt(curve, t) {
    const s = 1 - t;
    const a = s * s * s;
    const b = 3 * s * s * t;
    const c = 3 * s * t * t;
    const d = t * t * t;

    return [
        a * curve[0] + b * curve[2] + c * curve[4] + d * curve[6],
        a * curve[1] + b * curve[3] + c * curve[5] + d * curve[7],
    ];
}

function traceCurve(g, curve) {
    g.beginPath();
    g.moveTo(curve[0], curve[1]);
    g.bezierCurveTo(curve[2], curve[3], curve[4], curve[5], curve[6], curve[7]);
}

function paintHalo(g, x, y, radius, color, alpha) {
    const gradient = g.createRadialGradient(x, y, 0, x, y, radius);
    gradient.addColorStop(0, rgba(color, alpha));
    gradient.addColorStop(.45, rgba(color, alpha * .32));
    gradient.addColorStop(1, rgba(color, 0));
    g.fillStyle = gradient;
    g.fillRect(x - radius, y - radius, radius * 2, radius * 2);
}

function paintDot(g, x, y, radius, color, alpha, glow) {
    if (alpha <= .01) {
        return;
    }

    if (glow && radius > 1.5) {
        g.fillStyle = rgba(color, alpha * .13);
        g.beginPath();
        g.arc(x, y, radius * 3, 0, FULL_CIRCLE);
        g.fill();
    }

    g.fillStyle = rgba(color, alpha);
    g.beginPath();
    g.arc(x, y, radius, 0, FULL_CIRCLE);
    g.fill();
}

function paintBackground(g, scene, colors) {
    const { width, height, isStrip, cx, cy, radius, right } = scene;

    const ground = g.createRadialGradient(cx, cy, 0, cx, cy, Math.max(width, height) * .75);
    ground.addColorStop(0, colors.backgroundGlow);
    ground.addColorStop(1, colors.background);
    g.fillStyle = ground;
    g.fillRect(0, 0, width, height);

    if (colors.glow) {
        paintHalo(g, cx - radius * .8, cy, radius * 4.2, colors.ins, .17);
        paintHalo(g, cx + radius * .8, cy, radius * 4.6, colors.outs, .22);
    }

    const insStroke = g.createLinearGradient(0, 0, cx - radius, 0);
    insStroke.addColorStop(0, rgba(colors.ins, 0));
    insStroke.addColorStop(.55, rgba(colors.ins, .16));
    insStroke.addColorStop(1, rgba(colors.ins, .8));
    g.strokeStyle = insStroke;
    g.lineWidth = isStrip ? .8 : 1;
    for (const curve of scene.ins) {
        traceCurve(g, curve);
        g.stroke();
    }

    const outsStroke = g.createLinearGradient(cx + radius, 0, right, 0);
    outsStroke.addColorStop(0, rgba(colors.outs, .95));
    outsStroke.addColorStop(.5, rgba(colors.outs, .6));
    outsStroke.addColorStop(1, rgba(colors.outs, isStrip ? .06 : .3));
    g.strokeStyle = outsStroke;
    g.lineWidth = isStrip ? 1.2 : 1.6;
    for (const curve of scene.outs) {
        traceCurve(g, curve);
        g.lineTo(right, curve[7]);
        g.stroke();
    }
}

function paintFrame(g, scene, colors, seconds) {
    paintIns(g, scene, colors, seconds);
    paintOuts(g, scene, colors, seconds);
    paintCircle(g, scene, colors, seconds);

    if (scene.isStrip) {
        paintStripEdge(g, scene, colors);
    }
}

function paintIns(g, scene, colors, seconds) {
    const spread = scene.isStrip ? 26 : 62;

    for (const particle of scene.particles) {
        const t = (particle.start + seconds * particle.speed) % 1;
        const [x, y] = pointAt(scene.ins[particle.line], t);
        const distance = (1 - t) * (1 - t);
        const fade = Math.min(1, t * 6) * (t > .97 ? (1 - t) / .03 : 1);

        paintDot(
            g,
            x,
            y + particle.offset * spread * distance,
            particle.radius * (.55 + .6 * distance),
            colors.ins,
            particle.alpha * fade,
            colors.glow);
    }
}

function paintOuts(g, scene, colors, seconds) {
    const gap = scene.isStrip ? 20 : 34;
    const dotRadius = scene.isStrip ? 1.9 : 2.9;
    const fading = scene.isStrip ? .86 : .5;

    scene.outs.forEach((curve, index) => {
        const curveLength = curve[6] - curve[0];
        const total = scene.right - curve[0];
        const loop = Math.ceil(total / gap) * gap;
        const speed = 17 + ((index * 5) % 7) * 2.2;

        for (let start = 0; start < total; start += gap) {
            const passed = (start + seconds * speed) % loop;
            const [x, y] = passed < curveLength
                ? pointAt(curve, passed / curveLength)
                : [curve[0] + passed, curve[7]];

            paintDot(g, x, y, dotRadius, colors.outs, Math.min(1, passed / 12) * (1 - fading * passed / total), colors.glow);
        }
    });
}

function paintCircle(g, scene, colors, seconds) {
    const { cx, cy, radius } = scene;

    paintHalf(g, scene, colors, colors.ins, -1, seconds);
    paintHalf(g, scene, colors, colors.outs, 1, seconds);

    if (colors.glow) {
        paintHalo(g, cx, cy, radius * .8, colors.core, .2 + .05 * Math.sin(seconds * 1.5));
    }

    const slit = g.createLinearGradient(0, cy - radius, 0, cy + radius);
    slit.addColorStop(0, rgba(colors.core, 0));
    slit.addColorStop(.5, rgba(colors.core, 1));
    slit.addColorStop(1, rgba(colors.core, 0));
    g.fillStyle = slit;
    g.fillRect(cx - 1.2, cy - radius, 2.4, radius * 2);
}

// side: -1 — левая половина круга, 1 — правая.
function paintHalf(g, scene, colors, color, side, seconds) {
    const { cx, cy, radius } = scene;
    const from = side < 0 ? Math.PI / 2 : -Math.PI / 2;

    g.save();
    g.translate(cx + side * radius * .085, cy);
    g.beginPath();
    g.arc(0, 0, radius, from, from + Math.PI);
    g.closePath();

    g.fillStyle = colors.background;
    g.fill();

    const fill = g.createLinearGradient(0, 0, side * radius, 0);
    fill.addColorStop(0, rgba(color, colors.glow ? .1 : .06));
    fill.addColorStop(1, rgba(color, colors.glow ? .42 : .3));
    g.fillStyle = fill;
    g.fill();

    if (colors.glow) {
        g.shadowColor = rgba(color, .9);
        g.shadowBlur = radius * .5;
    }

    g.lineWidth = Math.max(1.8, radius * .026);
    g.strokeStyle = rgba(color, 1);
    g.stroke();
    g.shadowBlur = 0;

    g.clip();
    g.lineWidth = 1;
    for (let i = 1; i < 7; i++) {
        const wave = .5 + .5 * Math.sin(seconds * 1.5 - side * i * .9);
        g.strokeStyle = rgba(color, .14 + .34 * wave);
        g.beginPath();
        g.arc(0, 0, radius * (1 - i * .14), 0, FULL_CIRCLE);
        g.stroke();
    }

    g.restore();
}

function paintStripEdge(g, scene, colors) {
    const top = scene.height - 70;
    const background = parseHex(colors.background);
    const edge = g.createLinearGradient(0, top, 0, scene.height);
    edge.addColorStop(0, rgba(background, 0));
    edge.addColorStop(1, rgba(background, 1));
    g.fillStyle = edge;
    g.fillRect(0, top, scene.width, 70);
}
