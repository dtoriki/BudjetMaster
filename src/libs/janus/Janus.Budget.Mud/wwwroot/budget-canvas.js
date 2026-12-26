// Рисунки главной страницы: движение денег, остаток по дням и круг первого счёта.

const PHONE_QUERY = '(max-width: 900px)';
const REDUCED_MOTION_QUERY = '(prefers-reduced-motion: reduce)';
const THEME_ATTRIBUTE = 'data-janus-theme';
const MIN_FRAME_INTERVAL = 15;
const TIME_OFFSET = 40;
const SEED = 7;
const FULL_CIRCLE = Math.PI * 2;

const TIMELINE_LEFT = .045;
const TIMELINE_WIDTH = .91;
const TIMELINE_TOP = 64;
const TIMELINE_BOTTOM = 40;

/** Рисует доходы, которые стекаются к кругу, и расходы, которые из него выходят. */
export function startFlow(canvas, data) {
    return start(canvas, data, createFlow, paintFlow);
}

/** Рисует остаток за две недели до сегодняшнего дня и две недели после него. */
export function startTimeline(canvas, data) {
    return start(canvas, data, createTimeline, paintTimeline);
}

/** Рисует круг, к которому деньги приходят только после создания счёта. */
export function startFirstAccount(canvas, data) {
    return start(canvas, data, createFirstAccount, paintFirstAccount);
}

/*
 * Неподвижная часть рисунка строится один раз на отдельном холсте: createScene выводит её и возвращает
 * то, что нужно для движения. paintScene вызывается на каждый кадр.
 */
function start(canvas, initialData, createScene, paintScene) {
    const context = canvas.getContext('2d');
    const background = document.createElement('canvas');
    const phone = window.matchMedia(PHONE_QUERY);
    const reducedMotion = window.matchMedia(REDUCED_MOTION_QUERY);

    let data = initialData;
    let view = null;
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

        const target = background.getContext('2d');
        target.setTransform(scale, 0, 0, scale, 0, 0);
        view = { width, height, isPhone: phone.matches, colors: readColors(canvas), random: createRandom(SEED) };
        scene = createScene(target, view, data);
        paint(reducedMotion.matches ? 0 : performance.now());
    }

    function paint(time) {
        context.setTransform(1, 0, 0, 1, 0, 0);
        context.drawImage(background, 0, 0);
        context.setTransform(scale, 0, 0, scale, 0, 0);
        paintScene(context, view, scene, time / 1000 + TIME_OFFSET);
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
    const themeObserver = new MutationObserver(rebuild);

    resizeObserver.observe(canvas);
    themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: [THEME_ATTRIBUTE] });
    phone.addEventListener('change', rebuild);
    reducedMotion.addEventListener('change', updateMotion);
    document.addEventListener('visibilitychange', updateMotion);

    rebuild();
    updateMotion();

    return {
        update(value) {
            data = value;
            rebuild();
        },
        dispose() {
            cancelAnimationFrame(frame);
            resizeObserver.disconnect();
            themeObserver.disconnect();
            phone.removeEventListener('change', rebuild);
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
        line: read('--janus-line'),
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

function clear(target, view, x, y) {
    const { width, height, colors } = view;
    const radius = width * .5;

    target.fillStyle = colors.background;
    target.fillRect(0, 0, width, height);

    if (!colors.glow) {
        return;
    }

    const gradient = target.createRadialGradient(x, y, 0, x, y, radius);
    gradient.addColorStop(0, colors.backgroundGlow);
    gradient.addColorStop(1, `${colors.background}00`);
    target.fillStyle = gradient;
    target.fillRect(0, 0, width, height);
}

// Сверху и снизу рисунок плавно переходит в фон страницы.
function fadeEdges(target, view) {
    const { width, height, colors } = view;

    for (const [from, to] of [[0, 90], [height, height - 90]]) {
        const gradient = target.createLinearGradient(0, from, 0, to);
        gradient.addColorStop(0, colors.background);
        gradient.addColorStop(1, `${colors.background}00`);
        target.fillStyle = gradient;
        target.fillRect(0, Math.min(from, to), width, 90);
    }
}

function paintHalo(target, x, y, radius, color, alpha) {
    const gradient = target.createRadialGradient(x, y, 0, x, y, radius);
    gradient.addColorStop(0, rgba(color, alpha));
    gradient.addColorStop(.45, rgba(color, alpha * .32));
    gradient.addColorStop(1, rgba(color, 0));
    target.fillStyle = gradient;
    target.fillRect(x - radius, y - radius, radius * 2, radius * 2);
}

function paintDot(target, view, x, y, radius, color, alpha) {
    if (alpha <= .01) {
        return;
    }

    if (view.colors.glow) {
        target.fillStyle = rgba(color, alpha * .13);
        target.beginPath();
        target.arc(x, y, radius * 3, 0, FULL_CIRCLE);
        target.fill();
    }

    target.fillStyle = rgba(color, alpha);
    target.beginPath();
    target.arc(x, y, radius, 0, FULL_CIRCLE);
    target.fill();
}

// Точка кривой Безье [x0, y0, x1, y1, x2, y2, x3, y3] в доле пути t.
function pointAt(curve, t) {
    const s = 1 - t;
    const read = axis => s * s * s * curve[axis] + 3 * s * s * t * curve[axis + 2]
        + 3 * s * t * t * curve[axis + 4] + t * t * t * curve[axis + 6];

    return [read(0), read(1)];
}

function paintRing(target, view, circle, time, power) {
    const { colors } = view;
    const gap = .07;

    for (const side of [-1, 1]) {
        const color = side < 0 ? colors.ins : colors.outs;
        const strokeArc = radius => {
            target.beginPath();
            if (side < 0) {
                target.arc(circle.x, circle.y, radius, Math.PI / 2 + gap, Math.PI * 1.5 - gap);
            } else {
                target.arc(circle.x, circle.y, radius, -Math.PI / 2 + gap, Math.PI / 2 - gap);
            }
            target.stroke();
        };

        target.save();
        target.lineCap = 'round';

        if (colors.glow) {
            target.shadowColor = rgba(color, .9 * power);
            target.shadowBlur = 40;
        }

        target.lineWidth = 3;
        target.strokeStyle = rgba(color, .3 + .7 * power);
        strokeArc(circle.radius);

        target.shadowBlur = 0;
        target.lineWidth = 1;
        for (let i = 1; i < 5; i++) {
            const wave = .5 + .5 * Math.sin(time * 1.5 - side * i * .9);
            target.strokeStyle = rgba(color, (.1 + .3 * wave) * (1 - i * .17) * (.4 + .6 * power));
            strokeArc(circle.radius - i * 7);
        }

        target.restore();
    }
}

// data: { ins: суммы доходов, outs: суммы расходов, scale: доля радиуса круга, которую занимает большая сторона }.
function createFlow(target, view, data) {
    const { width, height, isPhone, colors, random } = view;
    const circle = { x: width / 2, y: isPhone ? 194 : 318, radius: isPhone ? 98 : 152 };

    clear(target, view, circle.x, circle.y);
    if (colors.glow) {
        paintHalo(target, circle.x - circle.radius * .9, circle.y, circle.radius * 2.7, colors.ins, .16);
        paintHalo(target, circle.x + circle.radius * .9, circle.y, circle.radius * 2.7, colors.outs, .17);
    }
    fadeEdges(target, view);

    const total = amounts => amounts.reduce((sum, amount) => sum + amount, 0);
    const biggest = Math.max(total(data.ins), total(data.outs));
    const thickness = biggest > 0 ? circle.radius * data.scale / biggest : 0;
    const particles = [];

    for (const side of [-1, 1]) {
        const amounts = side < 0 ? data.ins : data.outs;
        const color = side < 0 ? colors.ins : colors.outs;
        const top = isPhone ? 62 : 86;
        const bottom = isPhone ? height - 6 : height - 20;
        const reach = isPhone ? width / 2 + 12 : width / 2 - 282;
        const inner = circle.radius * .72;
        const bend = (reach - inner) * .5;
        let y = circle.y - total(amounts) * thickness / 2;

        amounts.forEach((amount, index) => {
            const size = Math.max(1.6, amount * thickness - 2);
            const innerY = y + amount * thickness / 2;
            const outerY = top + (index + .5) * (bottom - top) / amounts.length;
            const outerX = circle.x + side * reach;
            const innerX = circle.x + side * inner;
            const curve = [outerX, outerY, outerX - side * bend, outerY, innerX + side * bend, innerY, innerX, innerY];
            y += amount * thickness;

            paintBand(target, curve, size, color, colors.glow);

            const count = Math.max(3, Math.round(size * (isPhone ? .45 : .85)));
            for (let i = 0; i < count; i++) {
                particles.push({
                    curve,
                    side,
                    color,
                    start: random(),
                    speed: .05 + .05 * random(),
                    shift: (random() - .5) * Math.max(0, size - 5),
                    radius: (isPhone ? 1 : 1.3) + random() * 1.5,
                    alpha: .5 + .5 * random(),
                });
            }
        });
    }

    return { circle, particles };
}

function paintBand(target, curve, size, color, hasGlow) {
    const half = size / 2;
    const gradient = target.createLinearGradient(curve[0], 0, curve[6], 0);
    gradient.addColorStop(0, rgba(color, hasGlow ? .14 : .16));
    gradient.addColorStop(1, rgba(color, hasGlow ? .42 : .4));

    target.fillStyle = gradient;
    target.beginPath();
    target.moveTo(curve[0], curve[1] - half);
    target.bezierCurveTo(curve[2], curve[3] - half, curve[4], curve[5] - half, curve[6], curve[7] - half);
    target.lineTo(curve[6], curve[7] + half);
    target.bezierCurveTo(curve[4], curve[5] + half, curve[2], curve[3] + half, curve[0], curve[1] + half);
    target.closePath();
    target.fill();
}

function paintFlow(target, view, scene, time) {
    const { circle } = scene;

    for (const particle of scene.particles) {
        const progress = (particle.start + time * particle.speed) % 1;
        const [x, y] = pointAt(particle.curve, particle.side < 0 ? progress : 1 - progress);
        const alpha = particle.alpha * Math.min(1, progress * 7, (1 - progress) * 9);
        paintDot(target, view, x, y + particle.shift, particle.radius, particle.color, alpha);
    }

    target.fillStyle = view.colors.background;
    target.beginPath();
    target.arc(circle.x, circle.y, circle.radius, 0, FULL_CIRCLE);
    target.fill();

    if (view.colors.glow) {
        target.save();
        target.clip();
        paintHalo(target, circle.x, circle.y, circle.radius * 1.3, [66, 40, 88], .55);
        target.restore();
    }

    paintRing(target, view, circle, time, 1);
}

/*
 * data: { offsets: доли высоты для каждого дня, changes: знак изменения за день, ticks: доли высоты делений,
 * zero: доля высоты нуля, today: номер сегодняшнего дня }. Те же доли задают место подписей на странице.
 */
function createTimeline(target, view, data) {
    const { width, height, isPhone, colors, random } = view;
    const last = data.offsets.length - 1;
    const getX = day => (TIMELINE_LEFT + day / last * TIMELINE_WIDTH) * width;
    const getY = offset => TIMELINE_TOP + offset * (height - TIMELINE_TOP - TIMELINE_BOTTOM);
    const zeroY = getY(data.zero);

    clear(target, view, width / 2, height * .4);
    fadeEdges(target, view);

    target.lineWidth = 1;
    target.strokeStyle = colors.line;
    target.globalAlpha = .6;
    for (const tick of data.ticks) {
        target.beginPath();
        target.moveTo(getX(0), getY(tick));
        target.lineTo(getX(last), getY(tick));
        target.stroke();
    }
    target.globalAlpha = 1;

    const segments = [];
    for (let day = 1; day <= last; day++) {
        const from = getX(day - 1);
        const to = getX(day);
        const middle = (from + to) / 2;
        const fromY = getY(data.offsets[day - 1]);
        const toY = getY(data.offsets[day]);

        segments.push({
            isPlanned: day > data.today,
            change: data.changes[day],
            color: data.changes[day] > 0 ? colors.ins : data.changes[day] < 0 ? colors.outs : colors.core,
            curve: [from, fromY, middle, fromY, middle, toY, to, toY],
        });
    }

    segments.forEach(segment => paintCurtain(target, view, segment, zeroY));
    segments.forEach(segment => paintSegment(target, view, segment));

    const particles = [];
    for (let i = 0; i < (isPhone ? 40 : 110); i++) {
        particles.push({
            segment: segments[Math.floor(random() * segments.length)],
            place: random(),
            speed: .05 + .09 * random(),
            start: random(),
            radius: 1 + random() * 1.5,
        });
    }

    return { particles, zeroY, todayX: getX(data.today), todayY: getY(data.offsets[data.today]), bottomY: getY(1) };
}

// Свечение между линией остатка и нулём.
function paintCurtain(target, view, segment, zeroY) {
    const step = (view.isPhone ? 4 : 7) / (segment.curve[6] - segment.curve[0]);
    const alpha = (view.colors.glow ? .5 : .42) * (segment.isPlanned ? .5 : 1);

    target.lineWidth = 1;
    for (let t = 0; t < 1; t += step) {
        const [x, y] = pointAt(segment.curve, t);
        const gradient = target.createLinearGradient(0, y, 0, zeroY);
        gradient.addColorStop(0, rgba(segment.color, alpha));
        gradient.addColorStop(1, rgba(segment.color, 0));
        target.strokeStyle = gradient;
        target.beginPath();
        target.moveTo(x, y);
        target.lineTo(x, zeroY);
        target.stroke();
    }
}

function paintSegment(target, view, segment) {
    target.save();
    target.lineCap = 'round';

    if (segment.isPlanned) {
        target.setLineDash([2, 7]);
    }

    if (view.colors.glow) {
        target.shadowColor = rgba(segment.color, .9);
        target.shadowBlur = segment.change === 0 ? 16 : 36;
    }

    target.strokeStyle = rgba(segment.color, 1);
    target.lineWidth = view.isPhone ? 2.4 : 3.2;
    target.beginPath();
    target.moveTo(segment.curve[0], segment.curve[1]);
    target.bezierCurveTo(...segment.curve.slice(2));
    target.stroke();
    target.restore();
}

function paintTimeline(target, view, scene, time) {
    const { colors } = view;
    const { todayX, todayY, bottomY, zeroY } = scene;

    // Доходы поднимаются к линии, расходы опускаются от неё.
    for (const { segment, place, speed, start: phase, radius } of scene.particles) {
        const [x, y] = pointAt(segment.curve, place);
        const progress = (phase + time * speed) % 1;
        const distance = segment.change > 0 ? 1 - progress : progress;
        const alpha = (segment.isPlanned ? .4 : .85) * (1 - distance) * Math.min(1, progress * 6, (1 - progress) * 6);
        paintDot(target, view, x, y + (zeroY - y) * distance, radius, segment.color, alpha);
    }

    const wave = .5 + .5 * Math.sin(time * 1.4);
    if (colors.glow) {
        paintHalo(target, todayX, todayY, 120, colors.core, .24 + .08 * wave);
    }

    const beam = target.createLinearGradient(0, 36, 0, bottomY);
    beam.addColorStop(0, rgba(colors.core, 0));
    beam.addColorStop(.4, rgba(colors.core, .95));
    beam.addColorStop(1, rgba(colors.core, .05));
    target.fillStyle = beam;
    target.fillRect(todayX - 1, 36, 2, bottomY - 36);

    target.strokeStyle = rgba(colors.core, .5 - .3 * wave);
    target.lineWidth = 1;
    target.beginPath();
    target.arc(todayX, todayY, 12 + wave * 7, 0, FULL_CIRCLE);
    target.stroke();

    for (const [radius, color] of [[9, colors.background], [6, rgba(colors.core, 1)]]) {
        target.fillStyle = color;
        target.beginPath();
        target.arc(todayX, todayY, radius, 0, FULL_CIRCLE);
        target.fill();
    }
}

// data: { isCreated: создан ли счёт }.
function createFirstAccount(target, view, data) {
    const { width, height, isPhone, colors, random } = view;
    const power = data.isCreated ? 1 : 0;
    const radius = isPhone ? 98 : 152;
    const circle = { x: isPhone ? width / 2 : width * .3, y: height / 2, radius };
    const count = isPhone ? 7 : 11;
    const particles = [];

    clear(target, view, circle.x, circle.y);
    if (colors.glow) {
        paintHalo(target, circle.x - radius * .9, circle.y, radius * 2.7, colors.ins, .07 + .1 * power);
        paintHalo(target, circle.x + radius * .9, circle.y, radius * 2.7, colors.outs, .07 + .1 * power);
    }
    fadeEdges(target, view);

    for (const side of [-1, 1]) {
        const color = side < 0 ? colors.ins : colors.outs;
        const reach = isPhone ? width / 2 + 10 : side < 0 ? circle.x + 10 : width * .27;
        const spread = isPhone ? .46 : side < 0 ? .5 : .4;

        for (let i = 0; i < count; i++) {
            const u = i / (count - 1) * 2 - 1;
            const innerY = circle.y + u * radius * .62;
            const inner = Math.sqrt(radius * radius - (innerY - circle.y) ** 2) + 3;
            const bend = (reach - inner) * .5;
            const outerX = circle.x + side * reach;
            const outerY = circle.y + u * height * spread;
            const innerX = circle.x + side * inner;
            const curve = [outerX, outerY, outerX - side * bend, outerY, innerX + side * bend, innerY, innerX, innerY];

            const gradient = target.createLinearGradient(outerX, 0, innerX, 0);
            gradient.addColorStop(0, rgba(color, 0));
            gradient.addColorStop(1, rgba(color, .3 + .4 * power));
            target.strokeStyle = gradient;
            target.lineWidth = 1.2;
            target.beginPath();
            target.moveTo(curve[0], curve[1]);
            target.bezierCurveTo(...curve.slice(2));
            target.stroke();

            for (let j = 0; side < 0 && j < 5; j++) {
                particles.push({ curve, start: random(), speed: .05 + .05 * random(), radius: 1.2 + random() * 1.6 });
            }
        }
    }

    return { circle, power, particles: data.isCreated ? particles : [] };
}

function paintFirstAccount(target, view, scene, time) {
    for (const particle of scene.particles) {
        const progress = (particle.start + time * particle.speed) % 1;
        const [x, y] = pointAt(particle.curve, progress);
        paintDot(target, view, x, y, particle.radius, view.colors.ins, Math.min(1, progress * 7, (1 - progress) * 9));
    }

    paintRing(target, view, scene.circle, time, scene.power);
}
