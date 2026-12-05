-- OpenRGB 3D Spatial - link to the plugin through OpenRGB's SDK server (VLC Lua module)
-- Install: copy to %APPDATA%/vlc/lua/modules/openrgb_sdk.lua
-- Used by the Movie Sync scripts:  local sdk = require "openrgb_sdk"
--
-- OpenRGB runs the SDK server (SDK Server tab, Start Server; default 127.0.0.1:6742) and hands
-- our packets to the plugin. Each request: connect, OpenRGB's handshake, find the plugin in its
-- plugin list, send one Movie Sync request, read the answer, close.

local M = {}

M.DEFAULT_HOST = "127.0.0.1"
M.DEFAULT_PORT = 6742

local PLUGIN_NAME = "OpenRGB 3D Spatial LED Control"
local CLIENT_NAME = "VLC (OpenRGB 3D Spatial Movie Sync)"
local PROTOCOL_VERSION = 6
local PKT_REQUEST_PROTOCOL_VERSION = 40
local PKT_SET_CLIENT_NAME = 50
local PKT_GET_PLUGIN_LIST = 200
local PKT_PLUGIN_SPECIFIC = 201
local PLUGIN_MOVIE_SYNC = 10 -- plugin packet: Movie Sync request
local MAX_PACKET_BYTES = 8 * 1024 * 1024

local function u32(n)
  return string.char(n % 256, math.floor(n / 256) % 256, math.floor(n / 65536) % 256,
                     math.floor(n / 16777216) % 256)
end

local function read_u32(s, i)
  local a, b, c, d = s:byte(i, i + 3)
  return a + b * 256 + c * 65536 + d * 16777216
end

local function read_u16(s, i)
  local a, b = s:byte(i, i + 1)
  return a + b * 256
end

local function packet(dev_id, pkt_id, data)
  data = data or ""
  return "ORGB" .. u32(dev_id) .. u32(pkt_id) .. u32(#data) .. data
end

local function recv_exact(fd, n)
  local parts, got = {}, 0
  while got < n do
    local chunk = vlc.net.recv(fd, n - got)
    if not chunk or chunk == "" then
      return nil
    end
    parts[#parts + 1] = chunk
    got = got + #chunk
  end
  return table.concat(parts)
end

-- One packet from OpenRGB: pkt_id, data (nil when the connection closed or the data is bad).
local function read_packet(fd)
  local header = recv_exact(fd, 16)
  if not header or header:sub(1, 4) ~= "ORGB" then
    return nil
  end
  local pkt_id = read_u32(header, 9)
  local size = read_u32(header, 13)
  if size > MAX_PACKET_BYTES then
    return nil
  end
  local data = ""
  if size > 0 then
    data = recv_exact(fd, size)
    if not data then
      return nil
    end
  end
  return pkt_id, data
end

-- OpenRGB's plugin list: uint32 size, uint16 count, then per plugin name / description / version
-- (uint16 length + text with its 0), uint32 index, uint32 SDK version.
local function find_plugin(data)
  if #data < 6 then
    return nil
  end
  local pos = 5
  local count = read_u16(data, pos)
  pos = pos + 2
  for _ = 1, count do
    local strings = {}
    for s = 1, 3 do
      if pos + 1 > #data then
        return nil
      end
      local len = read_u16(data, pos)
      pos = pos + 2
      local text = data:sub(pos, pos + len - 1)
      pos = pos + len
      if text:sub(-1) == "\0" then
        text = text:sub(1, -2)
      end
      strings[s] = text
    end
    if pos + 7 > #data then
      return nil
    end
    local index = read_u32(data, pos)
    pos = pos + 8
    if strings[1] == PLUGIN_NAME then
      return index
    end
  end
  return nil
end

local function send(fd, bytes)
  local sent = vlc.net.send(fd, bytes)
  return sent and sent >= 0
end

-- Ask the plugin's Movie Sync (same requests as its HTTP Script API).
--   request: "GET /v1/catalog", "GET /v1/health" or "POST /v1/effect"
--   body:    JSON text for POST, or nil
-- Returns status, body (HTTP-style status number and JSON text), or nil, problem where problem
-- is "no_server", "no_plugin", "old_plugin" or "io".
function M.request(request, body, port, host)
  local fd = vlc.net.connect_tcp(host or M.DEFAULT_HOST, port or M.DEFAULT_PORT)
  if not fd or fd < 0 then
    return nil, "no_server"
  end
  local status, answer, problem = nil, nil, "io"
  local ok = pcall(function()
    local hello = packet(0, PKT_REQUEST_PROTOCOL_VERSION, u32(PROTOCOL_VERSION))
                  .. packet(0, PKT_SET_CLIENT_NAME, CLIENT_NAME .. "\0")
                  .. packet(0, PKT_GET_PLUGIN_LIST, nil)
    if not send(fd, hello) then
      return
    end
    local index = nil
    while true do
      local pkt_id, data = read_packet(fd)
      if not pkt_id then
        return
      end
      if pkt_id == PKT_GET_PLUGIN_LIST then
        index = find_plugin(data)
        break
      end
    end
    if not index then
      problem = "no_plugin"
      return
    end
    -- The protocol-version request after ours is always answered: if its answer comes first, the
    -- plugin did not answer ours (a version without Movie Sync over the SDK).
    local ask = packet(index, PKT_PLUGIN_SPECIFIC, u32(PLUGIN_MOVIE_SYNC) .. request .. "\n" .. (body or ""))
                .. packet(0, PKT_REQUEST_PROTOCOL_VERSION, u32(PROTOCOL_VERSION))
    if not send(fd, ask) then
      return
    end
    while true do
      local pkt_id, data = read_packet(fd)
      if not pkt_id then
        return
      end
      if pkt_id == PKT_REQUEST_PROTOCOL_VERSION then
        problem = "old_plugin"
        return
      end
      if pkt_id == PKT_PLUGIN_SPECIFIC and #data >= 8 and read_u32(data, 1) == PLUGIN_MOVIE_SYNC then
        status = read_u32(data, 5)
        answer = data:sub(9)
        problem = nil
        return
      end
    end
  end)
  vlc.net.close(fd)
  if not ok then
    return nil, "io"
  end
  if problem then
    return nil, problem
  end
  return status, answer
end

-- A line for the user about a request's outcome (nil when it worked).
function M.describe(status, body_or_problem)
  if status == nil then
    local problem = body_or_problem
    if problem == "no_server" then
      return "Can't reach OpenRGB's SDK server (in OpenRGB: SDK Server tab, Start Server)"
    elseif problem == "no_plugin" then
      return "OpenRGB is running, but the OpenRGB 3D Spatial plugin is not loaded in it"
    elseif problem == "old_plugin" then
      return "Update the OpenRGB 3D Spatial plugin (this script needs Movie Sync over OpenRGB's SDK)"
    end
    return "Lost the connection to OpenRGB's SDK server"
  end
  if status >= 200 and status < 300 then
    return nil
  end
  local err = (body_or_problem or ""):match('"error"%s*:%s*"(.-)"')
  return err or ("Movie Sync answered " .. tostring(status))
end

return M
