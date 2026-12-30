use std::{path::{Path,PathBuf}};
use altium::{sch,pcb,coord::CoordPoint};
use easyeda2altium::unified_library::{Input,Request,merge};
fn folder()->PathBuf{static NEXT:std::sync::atomic::AtomicU64=std::sync::atomic::AtomicU64::new(0);let p=std::env::temp_dir().join(format!("ls-unified-{}-{}-{}",std::process::id(),std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).unwrap().as_nanos(),NEXT.fetch_add(1,std::sync::atomic::Ordering::Relaxed)));std::fs::create_dir(&p).unwrap();p}
fn pair(root:&Path,code:&str,family:&str,step:&str)->Input{
 pair_named(root,code,family,step,"SAME_FOOTPRINT")
}
fn pair_named(root:&Path,code:&str,family:&str,step:&str,name:&str)->Input{
 let mut sch=sch::Library::default();
 for (key,value) in [("FontIdCount","2"),("FontName1","Times New Roman"),("Size1","10"),("FontName2",family),("Size2","8")]{sch.file_header_parameters.insert(key.into(),value.into());}
 let mut symbol=sch::Component::new("SAME_MODEL");symbol.lib_reference=Some("SAME_MODEL".into());symbol.add_default_labels("U",2);
 symbol.labels.push(sch::Label{text:"TEXT".into(),font_id:2,..Default::default()});
 symbol.pins.push(sch::Pin{name:Some("VCC".into()),designator:Some("1".into()),name_font_mode:2,name_custom_font_id:2,name_custom_color:0x123456,designator_font_mode:2,designator_custom_font_id:2,show_name:false,show_designator:true,..Default::default()});
 symbol.implementations.push(sch::Implementation{model_type:Some("PCBLIB".into()),model_name:Some(name.into()),..Default::default()});sch.components.push(symbol);
 let mut pcb=pcb::Library::default();let mut footprint=pcb::Component::new(name);
 footprint.additional_parameters.insert("LCSC Part".into(),code.into());
 footprint.pads.push(pcb::primitives::Pad{designator:Some("1".into()),..Default::default()});
 footprint.component_bodies.push(pcb::primitives::ComponentBody{model_embed:true,model_id:Some("same-model-id".into()),model_2d_location:CoordPoint::mils(33.0,-38.0),model_3d_rot_z:90.0,..Default::default()});
 pcb.components.push(footprint);pcb.models.push(pcb::Model3d{id:"same-model-id".into(),is_embedded:true,step_data:format!("ISO-10303-21;HEADER;ENDSEC;DATA;/*{step}*/ENDSEC;END-ISO-10303-21;"),..Default::default()});
 let s=root.join(format!("{code}.SchLib"));let p=root.join(format!("{code}.PcbLib"));std::fs::write(&s,sch.to_bytes().unwrap()).unwrap();std::fs::write(&p,pcb.to_bytes().unwrap()).unwrap();
 Input{code:Some(code.into()),symbol_name:Some("SAME_MODEL".into()),symbol_alias:Some(format!("LS_{code}_pair")),footprint_name:Some(name.into()),footprint_alias:Some(format!("LS_{code}_footprint")),symbol_path:s.to_string_lossy().into(),footprint_path:p.to_string_lossy().into(),footprint_content_hash:None,preserve_user_edits:false}
}
fn request(entries:Vec<Input>)->Request{Request{model_namespace:"aabbccddeeff00112233445566778899".into(),entries}}

#[test]
fn standard_aliases_share_matching_footprints_and_keep_legacy_links() {
    use easyeda2altium::slot_repair::footprint_content_hash;
    let dir = folder();
    let legacy = dir.join("legacy");
    merge(&request(vec![pair(&dir, "C99665", "Arial", "OLD")]), &legacy).unwrap();
    let mut first = pair(&dir, "C1", "Arial", "SAME STEP");
    let mut second = pair_named(&dir, "C2", "Arial", "SAME STEP", "PRIVATE_SOURCE_NAME");
    let mut different = pair(&dir, "C3", "Arial", "DIFFERENT STEP");
    let first_hash = footprint_content_hash(Path::new(&first.footprint_path)).unwrap();
    let second_hash = footprint_content_hash(Path::new(&second.footprint_path)).unwrap();
    let different_hash = footprint_content_hash(Path::new(&different.footprint_path)).unwrap();
    assert_eq!(first_hash, second_hash);
    assert_ne!(first_hash, different_hash);
    let mut second_library = pcb::Library::from_bytes(std::fs::read(&second.footprint_path).unwrap()).unwrap();
    second_library.components[0].pads[0].hole_size = altium::coord::Coord::from_mils(10.0);
    let different_pad = dir.join("different-pad.PcbLib");
    std::fs::write(&different_pad, second_library.to_bytes().unwrap()).unwrap();
    assert_ne!(first_hash, footprint_content_hash(&different_pad).unwrap());
    for (entry, hash) in [(&mut first, first_hash), (&mut second, second_hash), (&mut different, different_hash)] {
        entry.footprint_alias = Some(format!("SOT-23-3_{}", hash[..12].to_ascii_uppercase()));
        entry.footprint_content_hash = Some(hash);
    }
    let out = dir.join("project");
    let summary = merge(&request(vec![first, second, different, plain(&legacy)]), &out).unwrap();
    assert_eq!((summary.symbols, summary.footprints, summary.models), (4, 3, 3));
    let schematic = sch::Library::from_bytes(std::fs::read(out.with_extension("SchLib")).unwrap()).unwrap();
    let footprint_bytes = std::fs::read(out.with_extension("PcbLib")).unwrap();
    let footprints = pcb::Library::from_bytes(footprint_bytes.clone()).unwrap();
    let mut storage = altium::compound::CompoundFile::open(footprint_bytes).unwrap();
    let names: Vec<_> = schematic.components.iter().map(|symbol| {
        let model = &symbol.implementations[0];
        let name = model.model_name.as_deref().unwrap();
        assert_eq!(model.data_file_entities, vec![name]);
        assert!(footprints.component(name).is_some());
        assert!(storage.read_stream(&format!("{name}/Data")).is_ok());
        name
    }).collect();
    assert_eq!(names[0], names[1]);
    assert_ne!(names[0], names[2]);
    assert_eq!(names[3], "LS_C99665_footprint");
    std::fs::remove_dir_all(dir).unwrap();
}

#[test]
fn eco_addresses_ordinary_names_directly_and_retains_long_names() {
    use altium::compound::CompoundFile;
    let dir = folder();
    let stem = "P_C53664480_2ebff09e897562eb";
    let short = format!("{stem}012");
    let long = format!("{short}A");
    let names = [long.as_str(), short.as_str(), stem];
    let entries = names.iter().enumerate().map(|(i,name)| {
        let mut input = pair(&dir, &format!("C{i}"), "Arial", "model");
        input.footprint_alias = Some(name.to_string());
        input
    }).collect();
    let output = dir.join("Merged");
    merge(&request(entries), &output).unwrap();
    let bytes = std::fs::read(output.with_extension("PcbLib")).unwrap();
    let mut storage = CompoundFile::open(bytes.clone()).unwrap();
    for name in [&short[..], stem] {
        assert!(storage.read_stream(&format!("{name}/Data")).is_ok());
    }
    let parsed = pcb::Library::from_bytes(bytes).unwrap();
    assert_eq!(parsed.components.len(), 3);
    assert_eq!(parsed.section_keys.len(), 1);
    assert_ne!(parsed.section_keys[&long], short);
    assert!(storage.read_stream(&format!("{}/Data", parsed.section_keys[&long])).is_ok());
    std::fs::remove_dir_all(dir).unwrap();
}

#[test]
fn upgrading_generated_libraries_reserves_mechanical_one_in_downloads_and_project_history() {
    use altium::pcb::primitives::{Arc, Fill, Region, Text, Track};
    for historical in [false, true] {
        let folder = folder();
        let entry = pair(&folder, "C99665", "Arial", "STEP-PAYLOAD");
        let input_path = PathBuf::from(&entry.footprint_path);
        let mut legacy = pcb::Library::from_bytes(std::fs::read(&input_path).unwrap()).unwrap();
        let part = &mut legacy.components[0];
        if historical {
            let alias = "LS_C99665_1234567890abcdef1234";
            part.name = alias.into();
            let sch_path = &entry.symbol_path;
            let mut symbol = sch::Library::from_bytes(std::fs::read(sch_path).unwrap()).unwrap();
            symbol.components[0].implementations[0].model_name = Some(alias.into());
            std::fs::write(sch_path, symbol.to_bytes().unwrap()).unwrap();
        }
        part.arcs.push(Arc { layer: 57, ..Default::default() });
        part.tracks.push(Track { layer: 57, ..Default::default() });
        part.tracks.push(Track { layer: 33, ..Default::default() });
        part.regions.push(Region { layer: 57, ..Default::default() });
        part.fills.push(Fill { layer: 57, ..Default::default() });
        part.texts.push(Text { layer: 57, text: "old auxiliary text".into(), ..Default::default() });
        let original = legacy.to_bytes().unwrap();
        std::fs::write(&input_path, &original).unwrap();
        let input = if historical { plain(&input_path) } else { entry };
        let output = folder.join("merged");
        merge(&request(vec![input]), &output).unwrap();
        let pcb = pcb::Library::from_bytes(std::fs::read(output.with_extension("PcbLib")).unwrap()).unwrap();
        let sch = sch::Library::from_bytes(std::fs::read(output.with_extension("SchLib")).unwrap()).unwrap();
        let part = &pcb.components[0];
        assert_eq!(part.tracks.iter().map(|p| p.layer).collect::<Vec<_>>(), vec![33]);
        assert!(part.arcs.is_empty() && part.fills.is_empty() && part.regions.is_empty() && part.texts.is_empty());
        assert_eq!(part.pads[0].designator.as_deref(), Some("1"));
        assert_eq!(part.component_bodies[0].layer, easyeda2altium::body_layers::TOP);
        assert!(pcb.models[0].step_data.contains("STEP-PAYLOAD"));
        assert_eq!(sch.components[0].implementations[0].model_name.as_deref(), Some(part.name.as_str()));
        assert_eq!(std::fs::read(input_path).unwrap(), original);
        std::fs::remove_dir_all(folder).unwrap();
    }
}
fn plain(path:&Path)->Input{Input{code:None,symbol_name:None,symbol_alias:None,footprint_name:None,footprint_alias:None,symbol_path:path.with_extension("SchLib").to_string_lossy().into(),footprint_path:path.with_extension("PcbLib").to_string_lossy().into(),footprint_content_hash:None,preserve_user_edits:false}}
#[test]fn duplicate_human_names_keep_distinct_pairs_fonts_pins_and_step_resources(){
 let f=folder();let a=pair(&f,"C1","Arial","FIRST");let b=pair(&f,"C2","Courier New","SECOND");let before=std::fs::read(&a.symbol_path).unwrap();let out=f.join("LibrarySearch");
 let summary=merge(&request(vec![a,b]),&out).unwrap();assert_eq!((summary.symbols,summary.footprints,summary.models),(2,2,2));
 let sch=sch::Library::from_bytes(std::fs::read(out.with_extension("SchLib")).unwrap()).unwrap();let pcb=pcb::Library::from_bytes(std::fs::read(out.with_extension("PcbLib")).unwrap()).unwrap();
 for (i,family) in ["Arial","Courier New"].iter().enumerate(){
  let symbol=&sch.components[i];assert_eq!(symbol.implementations[0].model_name.as_deref(),Some(pcb.components[i].name.as_str()));assert!(!symbol.pins[0].show_name);assert!(symbol.pins[0].show_designator);
  assert_eq!(symbol.implementations[0].data_file_entities,vec![pcb.components[i].name.clone()]);assert_eq!(symbol.implementations[0].data_file_kinds,vec!["PCBLib"]);
  let id=symbol.labels[0].font_id;assert_eq!(sch.file_header_parameters[&format!("FontName{id}")],*family);
  let data=&symbol.additional_streams["PinTextData"];let mut ids=Vec::new();sch::binary::read_compressed_storage(data,|_,body|{ids.push(u16::from_le_bytes([body[1],body[2]]) as i32);Ok(())}).unwrap();assert_eq!(ids,vec![id]);
  let body=&pcb.components[i].component_bodies[0];assert_eq!(body.model_2d_location,CoordPoint::mils(33.0,-38.0));assert_eq!(body.model_3d_rot_z,90.0);
  let model=pcb.models.iter().find(|m|Some(&m.id)==body.model_id.as_ref()).unwrap();assert!(model.step_data.contains(if i==0{"FIRST"}else{"SECOND"}));
 }
 assert_ne!(pcb.models[0].id,pcb.models[1].id);assert_eq!(std::fs::read(f.join("C1.SchLib")).unwrap(),before);std::fs::remove_dir_all(f).unwrap();
}
#[test]fn project_merge_keeps_removed_or_older_parts_without_duplicates(){
 let f=folder();let first=f.join("old");merge(&request(vec![pair(&f,"C1","Arial","OLD")]),&first).unwrap();
 let current=f.join("new");merge(&request(vec![pair(&f,"C2","Arial","NEW")]),&current).unwrap();
 let project=f.join("project");let summary=merge(&request(vec![plain(&current),plain(&first),plain(&first)]),&project).unwrap();assert_eq!((summary.symbols,summary.footprints,summary.models),(2,2,2));std::fs::remove_dir_all(f).unwrap();
}
#[test]fn metadata_mismatch_does_not_publish_output_or_change_source(){
 let f=folder();let mut input=pair(&f,"C1","Arial","TEST");let old=std::fs::read(&input.footprint_path).unwrap();input.symbol_name=Some("WRONG".into());let out=f.join("bad");assert!(merge(&request(vec![input]),&out).is_err());assert!(!out.with_extension("SchLib").exists());assert_eq!(std::fs::read(f.join("C1.PcbLib")).unwrap(),old);std::fs::remove_dir_all(f).unwrap();
}
#[test]fn missing_embedded_model_is_rejected(){
 let f=folder();let input=pair(&f,"C1","Arial","TEST");let mut pcb=pcb::Library::from_bytes(std::fs::read(&input.footprint_path).unwrap()).unwrap();pcb.models.clear();std::fs::write(&input.footprint_path,pcb.to_bytes().unwrap()).unwrap();assert!(merge(&request(vec![input]),&f.join("bad")).is_err());std::fs::remove_dir_all(f).unwrap();
}
#[test]fn deleting_last_cache_entry_can_publish_valid_empty_libraries(){
 let f=folder();let out=f.join("empty");let result=merge(&request(vec![]),&out).unwrap();assert_eq!((result.symbols,result.footprints,result.models),(0,0,0));assert!(sch::Library::from_bytes(std::fs::read(out.with_extension("SchLib")).unwrap()).unwrap().components.is_empty());std::fs::remove_dir_all(f).unwrap();
}
#[test]fn preserve_user_edits_keeps_manual_changes_and_appends_new_parts(){
 let f=folder();
 let c1=pair(&f,"C1","Arial","FIRST");
 let c2=pair(&f,"C2","Arial","SECOND");
 let proj=f.join("project");
 merge(&request(vec![c1]),&proj).unwrap();

 // Simulate user manually editing C1's pin designator in SchLib and adding a Mechanical 1 track in PcbLib
 let mut edited_sch=sch::Library::from_bytes(std::fs::read(proj.with_extension("SchLib")).unwrap()).unwrap();
 edited_sch.components[0].pins[0].designator=Some("USER_PIN_99".into());
 std::fs::write(proj.with_extension("SchLib"),edited_sch.to_bytes().unwrap()).unwrap();

 let mut edited_pcb=pcb::Library::from_bytes(std::fs::read(proj.with_extension("PcbLib")).unwrap()).unwrap();
 let mut mech1=pcb::primitives::Track::default();mech1.layer=57;
 edited_pcb.components[0].tracks.push(mech1);
 std::fs::write(proj.with_extension("PcbLib"),edited_pcb.to_bytes().unwrap()).unwrap();

 // Now append C2 into the user-edited project library with user library FIRST & preserve_user_edits=true
 let mut user_in=plain(&proj);user_in.preserve_user_edits=true;
 let c1_cloud=pair(&f,"C1","Arial","FIRST");
 let out=f.join("merged");
 let summary=merge(&request(vec![user_in,c2,c1_cloud]),&out).unwrap();
 assert_eq!((summary.symbols,summary.footprints,summary.models),(2,2,2));

 let final_sch=sch::Library::from_bytes(std::fs::read(out.with_extension("SchLib")).unwrap()).unwrap();
 assert_eq!(final_sch.components[0].pins[0].designator.as_deref(),Some("USER_PIN_99"));
 let final_pcb=pcb::Library::from_bytes(std::fs::read(out.with_extension("PcbLib")).unwrap()).unwrap();
 assert!(final_pcb.components[0].tracks.iter().any(|t|t.layer==57));
 std::fs::remove_dir_all(f).unwrap();
}
#[test]fn preserve_user_edits_survives_external_footprints_and_second_merge(){
 let f=folder();
 let c1=pair(&f,"C1","Arial","FIRST");
 let c2=pair(&f,"C2","Arial","SECOND");
 let c3=pair(&f,"C3","Courier New","THIRD");
 let proj=f.join("project");
 merge(&request(vec![c1]),&proj).unwrap();

 // User edits C1's pin, adds a custom symbol referencing an EXTERNAL footprint
 // not present in LibrarySearch.PcbLib, and moves C1's 3D body to Mechanical 13 (layer 69).
 let mut edited_sch=sch::Library::from_bytes(std::fs::read(proj.with_extension("SchLib")).unwrap()).unwrap();
 edited_sch.components[0].pins[0].designator=Some("CUSTOM_P1".into());
 let mut custom_sym=edited_sch.components[0].clone();
 custom_sym.name="MY_COMPANY_PART".into();
 custom_sym.lib_reference=Some("MY_COMPANY_PART".into());
 custom_sym.implementations[0].model_name=Some("EXT_COMPANY_FP_0603".into());
 custom_sym.implementations[0].data_file_entities=vec!["Company.PcbLib".into()];
 edited_sch.section_keys.insert("MY_COMPANY_PART".into(),"S00000001".into());
 edited_sch.components.push(custom_sym);
 edited_sch.file_header_parameters.retain(|k,_| !k.eq_ignore_ascii_case("CompCount") && !k.to_ascii_lowercase().starts_with("libref") && !k.to_ascii_lowercase().starts_with("compdescr"));
 std::fs::write(proj.with_extension("SchLib"),edited_sch.to_bytes().unwrap()).unwrap();

 let mut edited_pcb=pcb::Library::from_bytes(std::fs::read(proj.with_extension("PcbLib")).unwrap()).unwrap();
 edited_pcb.components[0].component_bodies[0].layer=69;
 edited_pcb.components[0].component_bodies[0].layer_name="MECHANICAL13".into();
 if let Some(extra)=&mut edited_pcb.components[0].component_bodies[0].additional_parameters {extra.retain(|k,_| !k.eq_ignore_ascii_case("V7_LAYER"));}
 std::fs::write(proj.with_extension("PcbLib"),edited_pcb.to_bytes().unwrap()).unwrap();

 // Round 1: append C2 + global (containing original unedited C1)
 let global=f.join("global");
 merge(&request(vec![pair(&f,"C1","Arial","FIRST"),pair(&f,"C2","Arial","SECOND")]),&global).unwrap();
 let mut user_in1=plain(&proj);user_in1.preserve_user_edits=true;
 let round1=f.join("round1");
 let s1=merge(&request(vec![user_in1,c2,plain(&global)]),&round1).unwrap();
 assert_eq!((s1.symbols,s1.footprints,s1.models),(3,2,2));

 // Round 2: subsequent placement of C3 with round1 FIRST & preserve_user_edits=true
 let mut user_in2=plain(&round1);user_in2.preserve_user_edits=true;
 let round2=f.join("round2");
 let s2=merge(&request(vec![user_in2,c3,plain(&global)]),&round2).unwrap();
 assert_eq!((s2.symbols,s2.footprints,s2.models),(4,3,3));

 let final_sch=sch::Library::from_bytes(std::fs::read(round2.with_extension("SchLib")).unwrap()).unwrap();
 assert_eq!(final_sch.components[0].pins[0].designator.as_deref(),Some("CUSTOM_P1"));
 let custom=final_sch.components.iter().find(|c|c.name=="MY_COMPANY_PART").unwrap();
 assert_eq!(custom.implementations[0].model_name.as_deref(),Some("EXT_COMPANY_FP_0603"));
 assert_eq!(custom.implementations[0].data_file_entities,vec!["Company.PcbLib"]);

 let final_pcb=pcb::Library::from_bytes(std::fs::read(round2.with_extension("PcbLib")).unwrap()).unwrap();
 assert_eq!(final_pcb.components[0].component_bodies[0].layer,69);
 std::fs::remove_dir_all(f).unwrap();
}
