"use strict";
const test=require("node:test");
const assert=require("node:assert/strict");
const fs=require("node:fs");
const {buildTraces,OUTPUT}=require("../tools/export_unity_battle_traces.cjs");
test("battles recorded for the Unity engine match the current web engine",()=>{
 assert.ok(fs.readFileSync(OUTPUT,"utf8").replace(/\r\n/g,"\n")===buildTraces(),
  "run: node tools/export_unity_battle_traces.cjs, then the EditMode tests");
});
