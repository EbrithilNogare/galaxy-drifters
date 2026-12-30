// How fast this device's graphics card is: the time of a fixed, heavy drawing, in milliseconds for a million pixels (about 0.4 s of work, once; the browser keeps the number).
// The game turns it into a graphics preset (docs/design/07-ui-controls.md, Settings; data/graphics.json presetCost). -1: cannot tell.
(() => {
  const KEY = 'gd-gpu', W = 1280, H = 720;
  const kept = () => { try { return parseFloat(localStorage.getItem(KEY)) || 0; } catch (e) { return 0; } };

  function measure() {
    const canvas = document.createElement('canvas');
    canvas.width = W; canvas.height = H;
    const gl = canvas.getContext('webgl2', { antialias: false, powerPreference: 'high-performance' });
    if (!gl) return -1;
    const shader = (type, source) => { const s = gl.createShader(type); gl.shaderSource(s, source); gl.compileShader(s); return s; };
    const program = gl.createProgram();
    gl.attachShader(program, shader(gl.VERTEX_SHADER, `#version 300 es
void main(){vec2 q=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(q*2.-1.,0,1);}`));
    gl.attachShader(program, shader(gl.FRAGMENT_SHADER, `#version 300 es
precision highp float;out vec4 o;uniform float t;float h(vec2 q){return fract(sin(dot(q,vec2(12.9,78.2))+t)*43758.5);}
void main(){vec2 q=gl_FragCoord.xy*.01;float v=0.;for(int k=0;k<24;k++){vec2 f=floor(q);v+=h(f)*h(f+1.);q=q*1.7+v*.01;}o=vec4(v/24.);}`));
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) return -1;
    gl.useProgram(program);
    const time = gl.getUniformLocation(program, 't'), pixel = new Uint8Array(4);
    const run = n => {
      const from = performance.now();
      for (let k = 0; k < n; k++) { gl.uniform1f(time, k * .01); gl.drawArrays(gl.TRIANGLES, 0, 3); }
      gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel); // waits until the card is done
      return performance.now() - from;
    };
    run(1); run(2); // the first drawings build the shader
    let n = 1, ms = run(1);
    while (ms < 25 && n < 4096) { n *= 2; ms = run(n); }
    const each = [ms / n];
    while (each.length < 5) each.push(run(n) / n);
    each.sort((a, b) => a - b);
    const lose = gl.getExtension('WEBGL_lose_context');
    if (lose) lose.loseContext();
    return each[2] / (W * H / 1e6);
  }

  // again: the player asks for a new test in Settings.
  window.gdGpuTest = again => {
    if (navigator.webdriver) return -1;
    const before = kept();
    if (before > 0 && !again) return before;
    const found = measure();
    if (found > 0) try { localStorage.setItem(KEY, String(found)); } catch (e) { /* a private window keeps nothing */ }
    return found;
  };
  window.gdGpuKnown = () => navigator.webdriver || kept() > 0;
})();
